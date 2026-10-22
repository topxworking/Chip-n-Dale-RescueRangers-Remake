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
        [SerializeField] private GameObject breakEffectPrefab;
        [SerializeField] private bool destroyOnBreak = true;

        [Header("Weight Settings (น้ำหนัก)")]
        [SerializeField] private bool isHeavy = false;
        public bool IsHeavy => isHeavy;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        private Rigidbody _rb;
        private Collider _col;
        private Transform _holder;
        private GameObject _thrownBy;
        private GameObject _currentHolderOwner;
        private Quaternion _originalRotation;
        private bool _damageWhileHeld;

        private bool _hasBeenThrown = false;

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

        private void CheckOffScreen()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 viewportPos = cam.WorldToViewportPoint(transform.position);
            bool offScreen = viewportPos.z < 0f
                || viewportPos.x < -offScreenMargin || viewportPos.x > 1f + offScreenMargin
                || viewportPos.y < -offScreenMargin || viewportPos.y > 1f + offScreenMargin;

            if (offScreen)
            {
                Destroy(gameObject);
            }
        }

        public void PickUp(Transform holdPoint, GameObject owner = null)
        {
            IsHeld = true;
            _holder = holdPoint;
            _currentHolderOwner = owner;

            _col.isTrigger = true;

            _rb.isKinematic = true;
            _rb.useGravity = false;

            _rb.interpolation = RigidbodyInterpolation.None;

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
            _hasBeenThrown = true;
            IsHeld = false;
            _holder = null;
            _thrownBy = thrower;

            transform.SetParent(null);

            if (releasePosition.HasValue)
            {
                transform.position = releasePosition.Value;
                _rb.position = releasePosition.Value;
            }

            _rb.isKinematic = false;
            _rb.useGravity = false;
            transform.rotation = _originalRotation;
            _rb.linearVelocity = velocity;

            _rb.interpolation = RigidbodyInterpolation.Interpolate;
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
