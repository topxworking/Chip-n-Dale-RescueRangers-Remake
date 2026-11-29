using UnityEngine;
using System.Collections;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Interactables
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class HeavyThrowableBox : MonoBehaviour
    {
        [Header("Box Stats")]
        [SerializeField] private int damage = 1;
        [SerializeField] private GameObject breakEffectPrefab;
        [SerializeField] private bool destroyOnBreak = false;

        [Header("Heavy Physics")]
        [Tooltip("แรงโน้มถ่วงพิเศษที่ดึงให้กล่องตกเร็วขึ้น (ความรู้สึกหนัก)")]
        [SerializeField] private float extraGravity = 30f;
        [Tooltip("ความเร็วขั้นต่ำที่กล่องยังสามารถชนทำดาเมจศัตรูได้ (ต่ำกว่านี้ถือว่ากล่องหยุดนิ่งแล้ว)")]
        [SerializeField] private float minDamageSpeed = 1.5f;

        [Header("Collision Layers")]
        [Tooltip("เลเยอร์ของพื้น One Way Platform (ให้กล่องทะลุขึ้นไปได้)")]
        [SerializeField] private LayerMask oneWayPlatformMask;
        [Tooltip("เลเยอร์ของศัตรู (เช่น Enemy) สำหรับตรวจจับการชนทำดาเมจ")]
        [SerializeField] private LayerMask enemyMask;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        private Rigidbody _rb;
        private Collider _col;

        private Transform _holder;
        private GameObject _thrownBy;
        private GameObject _currentHolderOwner;

        private bool _damageWhileHeld;
        private bool _hasBeenThrown = false;
        private float _throwTimestamp;

        public bool IsHeld { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();

            _col.isTrigger = false;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.mass = 10f;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        }

        private void Update()
        {
            if ((IsHeld && _damageWhileHeld) || (!IsHeld && _hasBeenThrown))
            {
                CheckEnemyOverlap();
            }

            if (IsHeld) return;

            transform.rotation = Quaternion.identity;

            if (!_rb.isKinematic && _col != null)
            {
                Collider[] oneWayHits = Physics.OverlapBox(transform.position, _col.bounds.extents * 1.2f, Quaternion.identity, oneWayPlatformMask);
                foreach (var hit in oneWayHits)
                {
                    if (_rb.linearVelocity.y > 0f || transform.position.y < hit.bounds.max.y - 0.2f)
                    {
                        Physics.IgnoreCollision(_col, hit, true);
                    }
                    else
                    {
                        Physics.IgnoreCollision(_col, hit, false);
                    }
                }
            }

            if (!_hasBeenThrown) return;
            CheckOffScreen();
        }

        private void FixedUpdate()
        {
            if (!_rb.isKinematic && _hasBeenThrown)
            {
                if (_rb.useGravity)
                {
                    _rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
                }

                // เมื่อพ้นช่วงปล่อยของแรกๆ แล้ว หากกล่องหยุดนิ่งบนพื้นให้ปลดสถานะโยนทันที
                if (Time.time - _throwTimestamp > 0.15f)
                {
                    float horizontalSpeed = Mathf.Abs(_rb.linearVelocity.x);
                    float verticalSpeed = Mathf.Abs(_rb.linearVelocity.y);

                    if (horizontalSpeed < minDamageSpeed && verticalSpeed < 0.5f)
                    {
                        _hasBeenThrown = false;
                        _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
                    }
                }
            }
        }

        private bool IsMovingFastEnoughToDamage()
        {
            if (Time.time - _throwTimestamp <= 0.1f) return true;
            return _rb != null && !_rb.isKinematic && _rb.linearVelocity.sqrMagnitude >= (minDamageSpeed * minDamageSpeed);
        }

        private void CheckEnemyOverlap()
        {
            if (_col == null) return;
            if (!IsHeld && !IsMovingFastEnoughToDamage()) return;

            LayerMask mask = enemyMask.value == 0 ? ~0 : enemyMask;
            Collider[] hits = Physics.OverlapBox(
                _col.bounds.center,
                _col.bounds.extents * 1.05f,
                Quaternion.identity,
                mask,
                QueryTriggerInteraction.Collide
            );

            foreach (var hit in hits)
            {
                if (hit == _col) continue;
                HandleImpact(hit.gameObject);
                if (!_hasBeenThrown && !IsHeld) break;
            }
        }

        private void CheckOffScreen()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 viewportPos = cam.WorldToViewportPoint(transform.position);
            bool offScreen = viewportPos.z < 0f
                || viewportPos.x < -offScreenMargin || viewportPos.x > 1f + offScreenMargin
                || viewportPos.y < -offScreenMargin || viewportPos.y > 1f + offScreenMargin;

            if (offScreen) Destroy(gameObject);
        }

        public void PickUp(Transform holdPoint, GameObject owner = null)
        {
            IsHeld = true;
            _hasBeenThrown = false;
            _holder = holdPoint;
            _currentHolderOwner = owner;
            _thrownBy = owner;

            _col.isTrigger = true;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _damageWhileHeld = false;

            if (_holder != null)
            {
                transform.SetParent(_holder);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
        }

        public void SetDamageWhileHeld(bool enabled) => _damageWhileHeld = enabled;

        public void SetHolder(Transform newHolder)
        {
            if (!IsHeld) return;
            _holder = newHolder;
            transform.SetParent(_holder);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void PlaceOnGround(Vector3 position)
        {
            IsHeld = false;
            _hasBeenThrown = false;
            _holder = null;
            _damageWhileHeld = false;

            transform.SetParent(null);
            transform.position = position;
            transform.rotation = Quaternion.identity;

            _col.isTrigger = false;
            _rb.isKinematic = false;
            _rb.useGravity = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

            Physics.SyncTransforms();
        }

        public void Throw(Vector3 velocity, GameObject thrower, Vector3? releasePosition = null)
        {
            IsHeld = false;
            _hasBeenThrown = true;
            _throwTimestamp = Time.time;
            _holder = null;
            _thrownBy = thrower;

            transform.SetParent(null);
            transform.rotation = Quaternion.identity;

            if (releasePosition.HasValue)
            {
                transform.position = releasePosition.Value;
            }

            _col.isTrigger = false;
            _rb.isKinematic = false;
            _rb.useGravity = true;

            _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            _rb.linearVelocity = velocity;

            if (thrower != null && thrower.TryGetComponent(out Collider throwerCol))
            {
                StartCoroutine(IgnoreCollisionRoutine(throwerCol));
            }
        }

        private IEnumerator IgnoreCollisionRoutine(Collider throwerCol)
        {
            Physics.IgnoreCollision(_col, throwerCol, true);
            yield return new WaitForSeconds(0.2f);

            if (_col != null && throwerCol != null)
            {
                Physics.IgnoreCollision(_col, throwerCol, false);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if ((IsHeld && _damageWhileHeld) || (!IsHeld && _hasBeenThrown && IsMovingFastEnoughToDamage()))
            {
                HandleImpact(collision.gameObject);
            }

            if (_hasBeenThrown && !_rb.isKinematic)
            {
                if (collision.contacts.Length > 0 && collision.contacts[0].normal.y > 0.5f)
                {
                    if (_rb.linearVelocity.y < -3.5f)
                    {
                        _hasBeenThrown = false;
                        _rb.linearVelocity = new Vector3(0, _rb.linearVelocity.y, 0);

                        if (((1 << collision.gameObject.layer) & oneWayPlatformMask) != 0)
                        {
                            _rb.isKinematic = true;
                        }
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsHeld && !_damageWhileHeld) return;
            if (!IsHeld && (!_hasBeenThrown || !IsMovingFastEnoughToDamage())) return;

            HandleImpact(other.gameObject);
        }

        private void HandleImpact(GameObject hitObject)
        {
            if (hitObject == _currentHolderOwner || hitObject == _thrownBy) return;
            if (hitObject.GetComponent<PlayerHealth>() != null || hitObject.GetComponentInParent<PlayerHealth>() != null) return;

            IDamageable damageable = hitObject.GetComponentInParent<IDamageable>();
            bool isEnemy = damageable != null || hitObject.CompareTag("Enemy");

            if (!isEnemy) return;

            if (IsHeld && _damageWhileHeld)
            {
                if (damageable != null)
                {
                    damageable.TakeDamage(damage);
                }

                if (_currentHolderOwner != null && _currentHolderOwner.TryGetComponent(out PlayerThrow playerThrow))
                {
                    playerThrow.PopPlayerOntopOfHeavyBox(this);
                }
                return;
            }

            if (damageable != null)
            {
                damageable.TakeDamage(damage);
                BreakBox();
            }
        }

        private void BreakBox()
        {
            if (breakEffectPrefab != null)
                Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);

            if (destroyOnBreak) Destroy(gameObject);
        }
    }
}
