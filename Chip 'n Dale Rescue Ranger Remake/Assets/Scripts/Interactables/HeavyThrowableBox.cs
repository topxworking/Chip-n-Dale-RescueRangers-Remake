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

        [Header("Collision Layers")]
        [Tooltip("เลเยอร์ของพื้น One Way Platform (ให้กล่องทะลุขึ้นไปได้)")]
        [SerializeField] private LayerMask oneWayPlatformMask;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        private Rigidbody _rb;
        private Collider _col;

        private Transform _holder;
        private GameObject _thrownBy;
        private GameObject _currentHolderOwner;

        private bool _damageWhileHeld;
        private bool _hasBeenThrown = false;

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
            if (IsHeld) return;

            transform.rotation = Quaternion.identity;

            // ระบบทะลุ One-Way Platform แบบ 3D
            if (!_rb.isKinematic && _col != null)
            {
                // ขยายกล่องสแกนให้ใหญ่กว่าตัวกล่องจริงนิดนึงเพื่อเช็คการชนล่วงหน้า
                Collider[] oneWayHits = Physics.OverlapBox(transform.position, _col.bounds.extents * 1.2f, Quaternion.identity, oneWayPlatformMask);
                foreach (var hit in oneWayHits)
                {
                    // ถ้ากล่องกำลังพุ่งขึ้น หรือ จุดศูนย์กลางกล่องยังอยู่ต่ำกว่าพื้นผิวด้านบนของ One-Way
                    if (_rb.linearVelocity.y > 0f || transform.position.y < hit.bounds.max.y - 0.2f)
                    {
                        Physics.IgnoreCollision(_col, hit, true); // ทะลุได้
                    }
                    else
                    {
                        // ถ้ากำลังร่วงลงมาและอยู่สูงกว่าพื้นผิวแล้ว ให้กลับมาชนได้ เพื่อให้วางอยู่ข้างบนได้
                        Physics.IgnoreCollision(_col, hit, false);
                    }
                }
            }

            if (!_hasBeenThrown) return;
            CheckOffScreen();
        }

        private void FixedUpdate()
        {
            if (!_rb.isKinematic && _rb.useGravity && _hasBeenThrown)
            {
                _rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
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

        public void Throw(Vector3 velocity, GameObject thrower, Vector3? releasePosition = null)
        {
            IsHeld = false;
            _hasBeenThrown = true;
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
            if (_hasBeenThrown && !_rb.isKinematic)
            {
                if (collision.contacts.Length > 0 && collision.contacts[0].normal.y > 0.5f)
                {
                    _hasBeenThrown = false;
                    _rb.linearVelocity = new Vector3(0, _rb.linearVelocity.y, 0);

                    // เมื่อแตะพื้น One-Way ล็อคแกนให้แน่น เพื่อป้องกันบัคร่วงเวลากระโดดลงจาก One-Way
                    if (((1 << collision.gameObject.layer) & oneWayPlatformMask) != 0)
                    {
                        _rb.isKinematic = true;
                    }
                }
            }

            if (IsHeld && !_damageWhileHeld) return;
            if (!IsHeld && !_hasBeenThrown) return;

            HandleImpact(collision.gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsHeld && !_damageWhileHeld) return;
            if (!IsHeld && !_hasBeenThrown) return;

            HandleImpact(other.gameObject);
        }

        private void HandleImpact(GameObject hitObject)
        {
            if (hitObject == _currentHolderOwner || hitObject == _thrownBy) return;
            if (hitObject.GetComponent<PlayerHealth>() != null || hitObject.GetComponentInParent<PlayerHealth>() != null) return;

            if (hitObject.TryGetComponent(out IDamageable damageable))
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
