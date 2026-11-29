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

        [Header("Collision Layers")]
        [Tooltip("เลเยอร์ของศัตรู (เช่น Enemy) สำหรับตรวจจับการชนทำดาเมจ")]
        [SerializeField] private LayerMask enemyMask;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        [Header("Throw Effects")]
        [SerializeField] private ParticleSystem throwTrailParticle;

        private Rigidbody _rb;
        private Collider _col;
        private Transform _holder;
        private GameObject _thrownBy;
        private GameObject _currentHolderOwner;
        private Quaternion _originalRotation;
        private bool _damageWhileHeld;

        private bool _hasBeenThrown = false;
        private bool _isBroken = false;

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

            if (throwTrailParticle != null) throwTrailParticle.Stop();
        }

        private void Update()
        {
            if (_isBroken) return;

            if ((IsHeld && _damageWhileHeld) || (!IsHeld && _hasBeenThrown))
            {
                CheckEnemyOverlap();
            }

            if (!_hasBeenThrown || IsHeld) return;
            CheckOffScreen();
        }

        private void CheckEnemyOverlap()
        {
            if (_col == null || _isBroken) return;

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
                if (_isBroken) break;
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

            if (throwTrailParticle != null) throwTrailParticle.Stop();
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

            if (throwTrailParticle != null) throwTrailParticle.Play();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsHeld && !_damageWhileHeld) return;
            if (!IsHeld && !_hasBeenThrown) return;

            HandleImpact(other.gameObject);
        }

        private void HandleImpact(GameObject hitObject)
        {
            if (_isBroken) return;
            if (hitObject == _currentHolderOwner || hitObject == _thrownBy) return;
            if (hitObject.GetComponent<PlayerHealth>() != null || hitObject.GetComponentInParent<PlayerHealth>() != null) return;

            IDamageable damageable = hitObject.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(damage);
                BreakBox();
            }
        }

        private void BreakBox()
        {
            if (_isBroken) return;
            _isBroken = true;

            if (breakEffectPrefab != null)
                Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);

            if (throwTrailParticle != null)
            {
                throwTrailParticle.Stop();
                throwTrailParticle.transform.SetParent(null);
                Destroy(throwTrailParticle.gameObject, 2f);
            }

            GetComponent<ItemContainer>()?.DropItem();

            if (destroyOnBreak) Destroy(gameObject);
        }
    }
}
