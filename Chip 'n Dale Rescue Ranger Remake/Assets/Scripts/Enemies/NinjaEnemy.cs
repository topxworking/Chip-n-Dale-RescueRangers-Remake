using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class NinjaSquirrelEnemy : MonoBehaviour, IDamageable
    {
        private enum State { Idle, GlidingPhase1, Paused, GlidingPhase2, Defeated }

        [Header("Health")]
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private GameObject defeatEffectPrefab;

        [Header("Detection (กรอบสี่เหลี่ยมการมองเห็น)")]
        [Tooltip("ระยะห่างแนวนอน (ซ้าย-ขวา) ที่ผู้เล่นเข้ามาแล้วนินจาจะตื่น")]
        [SerializeField] private float detectionDistanceX = 7f;
        [Tooltip("ระยะห่างแนวตั้ง (บน-ล่าง) ที่ผู้เล่นเข้ามาแล้วนินจาจะตื่น")]
        [SerializeField] private float detectionDistanceY = 10f;

        [Header("Glide Settings (ร่อน 45 องศา)")]
        [SerializeField] private float glideSpeed = 6f;
        [Tooltip("เวลาร่อนก่อนเบรก")]
        [SerializeField] private float timeBeforePause = 0.4f;
        [Tooltip("เวลาหยุดพักกลางอากาศ")]
        [SerializeField] private float pauseDuration = 0.5f;

        [Header("Contact Damage")]
        [SerializeField] private float contactRadius = 0.8f;
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactDamageInterval = 1f;
        [SerializeField] private LayerMask playerMask;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        private Collider _collider;
        private State _state = State.Idle;
        private Transform _player;

        private float _glideDirection;
        private float _stateTimer;
        private float _contactTimer;
        private int _currentHealth;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
            _currentHealth = maxHealth;
        }

        private void Start()
        {
            var playerCtrl = FindFirstObjectByType<PlayerController>();
            if (playerCtrl != null) _player = playerCtrl.transform;
        }

        private void Update()
        {
            if (_state == State.Defeated) return;

            switch (_state)
            {
                case State.Idle:
                    DetectPlayer();
                    break;
                case State.GlidingPhase1:
                    DoGlide();
                    HandlePhaseTimer(State.Paused, pauseDuration);
                    break;
                case State.Paused:
                    HandlePhaseTimer(State.GlidingPhase2, 0f);
                    break;
                case State.GlidingPhase2:
                    DoGlide();
                    CheckOffScreen();
                    break;
            }

            CheckContactDamage();
            _contactTimer -= Time.deltaTime;
        }

        private void DetectPlayer()
        {
            if (_player == null) return;

            float distX = Mathf.Abs(transform.position.x - _player.position.x);
            float distY = Mathf.Abs(transform.position.y - _player.position.y);

            if (distX <= detectionDistanceX && distY <= detectionDistanceY)
            {
                _glideDirection = Mathf.Sign(_player.position.x - transform.position.x);
                if (_glideDirection == 0) _glideDirection = -1f;

                Flip(_glideDirection);

                _state = State.GlidingPhase1;
                _stateTimer = timeBeforePause;
            }
        }

        private void DoGlide()
        {
            Vector3 moveDirection = new Vector3(_glideDirection, -1f, 0f).normalized;
            transform.position += moveDirection * glideSpeed * Time.deltaTime;
        }

        private void HandlePhaseTimer(State nextState, float nextStateTimer)
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _state = nextState;
                _stateTimer = nextStateTimer;
            }
        }

        private void Flip(float direction)
        {
            float yRotation = direction < 0 ? -90f : 90f;
            transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
        }

        private void CheckOffScreen()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 viewportPos = cam.WorldToViewportPoint(transform.position);
            bool offScreen = viewportPos.z < 0f
                || viewportPos.x < -offScreenMargin
                || viewportPos.x > 1f + offScreenMargin
                || viewportPos.y < -offScreenMargin;

            if (offScreen) Destroy(gameObject);
        }

        public void TakeDamage(int amount)
        {
            if (_state == State.Defeated) return;
            _currentHealth -= amount;
            if (_currentHealth <= 0)
            {
                _state = State.Defeated;
                if (defeatEffectPrefab != null) Instantiate(defeatEffectPrefab, transform.position, Quaternion.identity);
                Destroy(gameObject);
            }
        }

        private void CheckContactDamage()
        {
            if (_contactTimer > 0f) return;
            Collider[] hits = Physics.OverlapSphere(transform.position, contactRadius, playerMask);
            foreach (var hit in hits)
            {
                PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(contactDamage);
                    _contactTimer = contactDamageInterval;
                    break;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 boxSize = new Vector3(detectionDistanceX * 2f, detectionDistanceY * 2f, 0f);
            Gizmos.DrawWireCube(transform.position, boxSize);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, contactRadius);

            Gizmos.color = Color.cyan;
            float phase1Distance = glideSpeed * timeBeforePause;

            Vector3 dirRight = new Vector3(1f, -1f, 0f).normalized;
            Vector3 pausePosRight = transform.position + (dirRight * phase1Distance);
            Gizmos.DrawLine(transform.position, pausePosRight);
            Gizmos.DrawWireSphere(pausePosRight, 0.3f);
            Gizmos.DrawLine(pausePosRight, pausePosRight + (dirRight * 5f));

            Vector3 dirLeft = new Vector3(-1f, -1f, 0f).normalized;
            Vector3 pausePosLeft = transform.position + (dirLeft * phase1Distance);
            Gizmos.DrawLine(transform.position, pausePosLeft);
            Gizmos.DrawWireSphere(pausePosLeft, 0.3f);
            Gizmos.DrawLine(pausePosLeft, pausePosLeft + (dirLeft * 5f));
        }
    }
}
