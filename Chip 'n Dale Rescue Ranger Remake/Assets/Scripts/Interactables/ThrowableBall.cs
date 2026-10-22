using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Interactables
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ThrowableBall : MonoBehaviour
    {
        [Header("Ball Stats")]
        [SerializeField] private int damage = 1;
        [SerializeField] private GameObject hitEffectPrefab;

        [Header("Bounce Settings (ตั้งค่าการเด้ง)")]
        [SerializeField] private LayerMask bounceMask;
        [Tooltip("แรงเด้งจากพื้น")]
        [SerializeField] private float bounceMultiplier = 0.6f;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        private const float SurfaceThreshold = 0.35f;

        private Rigidbody _rb;
        private Collider _col;
        private Transform _holder;
        private GameObject _thrownBy;
        private GameObject _currentHolderOwner;
        private Quaternion _originalRotation;
        private Vector3 _preVelocity;

        private bool _damageWhileHeld;
        private bool _hasBeenThrown = false;
        private bool _hitCeiling = false;
        private int _groundBounceCount = 0;

        private bool _pendingFloor;
        private bool _pendingCeiling;
        private bool _pendingWall;
        private float _pendingWallNormalX;

        public bool IsHeld { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
            _originalRotation = transform.rotation;

            _col.isTrigger = false;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        private void Update()
        {
            if (!_hasBeenThrown || IsHeld) return;
            CheckOffScreen();
        }

        private void FixedUpdate()
        {
            if (IsHeld && _holder != null)
            {
                _rb.MovePosition(_holder.position);
                return;
            }

            if (!_hasBeenThrown || _rb.isKinematic)
            {
                ClearPending();
                return;
            }

            if (_pendingFloor || _pendingCeiling || _pendingWall)
            {
                ResolveBounce();
                ClearPending();
            }

            if (!_rb.isKinematic) _preVelocity = _rb.linearVelocity;
        }

        private void ClearPending()
        {
            _pendingFloor = false;
            _pendingCeiling = false;
            _pendingWall = false;
            _pendingWallNormalX = 0f;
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
            _holder = holdPoint;
            _currentHolderOwner = owner;

            _col.isTrigger = true;
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.rotation = _originalRotation;
            _damageWhileHeld = false;
            ClearPending();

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
            _hasBeenThrown = true;
            IsHeld = false;
            _holder = null;
            _thrownBy = thrower;
            _groundBounceCount = 0;
            _hitCeiling = false;
            _preVelocity = velocity;
            ClearPending();

            transform.SetParent(null);

            if (releasePosition.HasValue)
            {
                transform.position = releasePosition.Value;
                _rb.position = releasePosition.Value;
            }

            _col.isTrigger = false;
            _rb.isKinematic = false;
            _rb.useGravity = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.rotation = _originalRotation;
            _rb.linearVelocity = velocity;

            if (_thrownBy != null)
            {
                Collider[] throwerCols = _thrownBy.GetComponentsInChildren<Collider>();
                foreach (var c in throwerCols)
                {
                    Physics.IgnoreCollision(_col, c, true);
                }
            }
        }

        private void RestoreThrowerCollision()
        {
            if (_thrownBy != null && _col != null)
            {
                Collider[] throwerCols = _thrownBy.GetComponentsInChildren<Collider>();
                foreach (var c in throwerCols)
                {
                    if (c != null) Physics.IgnoreCollision(_col, c, false);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsHeld && !_damageWhileHeld) return;
            if (!IsHeld && !_hasBeenThrown) return;

            HandleDamage(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsHeld && !_damageWhileHeld) return;
            if (!IsHeld && !_hasBeenThrown) return;

            HandleDamage(collision.gameObject);

            if ((bounceMask.value & (1 << collision.gameObject.layer)) != 0)
            {
                RecordContacts(collision);
            }
        }

        private void RecordContacts(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector3 n = collision.GetContact(i).normal;

                if (n.y > SurfaceThreshold)
                {
                    _pendingFloor = true;
                }
                else if (n.y < -SurfaceThreshold)
                {
                    _pendingCeiling = true;
                }
                else
                {
                    _pendingWall = true;
                    _pendingWallNormalX += n.x;
                }
            }
        }

        private void HandleDamage(GameObject hitObject)
        {
            if (hitObject == _currentHolderOwner || hitObject == _thrownBy) return;
            if (hitObject.GetComponent<PlayerHealth>() != null || hitObject.GetComponentInParent<PlayerHealth>() != null) return;

            if (hitObject.TryGetComponent(out IDamageable damageable))
            {
                damageable.TakeDamage(damage);
                if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            }
        }

        private void ResolveBounce()
        {
            Vector3 pre = _preVelocity;
            Vector3 newVel;

            if (_pendingFloor && pre.y <= 0.5f)
            {
                float impactSpeed = Mathf.Abs(pre.y);
                bool tooSlow = !_hitCeiling && impactSpeed < 1.5f;

                if (tooSlow || _groundBounceCount >= 1)
                {
                    StopBall();
                    return;
                }

                _groundBounceCount++;
                _hitCeiling = false;

                float bounceY = Mathf.Max(impactSpeed * bounceMultiplier, 5f);
                newVel = new Vector3(pre.x * 0.5f, bounceY, 0f);
            }
            else if (_pendingCeiling && pre.y >= -0.5f)
            {
                newVel = new Vector3(pre.x, -Mathf.Abs(pre.y) * 0.5f, 0f);

                _groundBounceCount = 0;
                _hitCeiling = true;
            }
            else if (_pendingWall)
            {
                float dir = Mathf.Abs(_pendingWallNormalX) > 0.01f
                    ? Mathf.Sign(_pendingWallNormalX)
                    : -Mathf.Sign(pre.x);

                newVel = new Vector3(Mathf.Abs(pre.x) * 0.3f * dir, pre.y, 0f);

                if (!_hitCeiling) _groundBounceCount = 1;
            }
            else
            {
                return;
            }

            _rb.useGravity = true;
            _rb.linearVelocity = newVel;

            RestoreThrowerCollision();
            _thrownBy = null;
        }

        private void StopBall()
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.useGravity = false;
            _hasBeenThrown = false;
            _rb.isKinematic = true;
            _col.isTrigger = false;

            RestoreThrowerCollision();
            _thrownBy = null;
        }
    }
}
