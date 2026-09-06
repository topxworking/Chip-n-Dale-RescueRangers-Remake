using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Interactables
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ThrowableBox : MonoBehaviour
    {
        [Header("Box Stats")]
        [SerializeField] private int damage = 1;
        [SerializeField] private float breakOnImpactSpeed = 6f;
        [SerializeField] private GameObject breakEffectPrefab;
        [SerializeField] private bool destroyOnBreak = true;

        private Rigidbody _rb;
        private Collider _col;
        private Transform _holder;
        private GameObject _thrownBy;
        private GameObject _currentHolderOwner;
        private Quaternion _originalRotation;
        private bool _damageWhileHeld;

        public bool IsHeld { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
            _originalRotation = transform.rotation;

            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        private void FixedUpdate()
        {
            if (IsHeld && _holder != null)
            {
                _rb.MovePosition(_holder.position);
            }
        }

        public void PickUp(Transform holdPoint, GameObject owner = null)
        {
            IsHeld = true;
            _holder = holdPoint;
            _currentHolderOwner = owner;
            _rb.isKinematic = true;
            _rb.useGravity = true;
            _rb.rotation = _originalRotation;
            _col.isTrigger = true;
            _damageWhileHeld = false;
        }

        public void SetDamageWhileHeld(bool enabled) => _damageWhileHeld = enabled;

        public void SetHolder(Transform newHolder)
        {
            if (!IsHeld) return;
            _holder = newHolder;
        }

        public void Throw(Vector3 velocity, GameObject thrower, Vector3? releasePosition = null)
        {
            IsHeld = false;
            _holder = null;
            _thrownBy = thrower;

            if (releasePosition.HasValue)
                _rb.position = releasePosition.Value;

            _rb.isKinematic = false;
            _rb.useGravity = false;
            _rb.rotation = _originalRotation;
            transform.SetParent(null);
            _rb.linearVelocity = velocity;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsHeld) return;
            HandleImpact(collision.gameObject, collision.relativeVelocity.magnitude);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsHeld && !_damageWhileHeld) return;
            HandleImpact(other.gameObject, float.MaxValue);
        }

        private void HandleImpact(GameObject hitObject, float impactSpeed)
        {
            if (hitObject == _currentHolderOwner) return;

            if (hitObject.TryGetComponent(out IDamageable damageable))
            {
                damageable.TakeDamage(damage);
                BreakBox();
                return;
            }

            if (hitObject == _thrownBy) return;

            if (impactSpeed >= breakOnImpactSpeed)
                BreakBox();
        }

        private void BreakBox()
        {
            if (breakEffectPrefab != null)
                Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);

            if (destroyOnBreak) Destroy(gameObject);
        }
    }
}
