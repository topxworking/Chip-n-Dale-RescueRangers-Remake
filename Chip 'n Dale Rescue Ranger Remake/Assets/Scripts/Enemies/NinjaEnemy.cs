using System.Collections;
using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class NinjaSquirrelEnemy : MonoBehaviour, IDamageable
    {
        private enum State { Idle, GlidingPhase1, Paused, GlidingPhase2, Defeated }

        [Header("Health & Effects")]
        [SerializeField] private int maxHealth = 1;
        [Tooltip("Particle เอฟเฟกต์ตอนโดนโจมตี")]
        [SerializeField] private GameObject hitEffectPrefab;
        [SerializeField] private Vector3 hitEffectOffset = new Vector3(0f, 0.5f, 0f);
        [Tooltip("Particle ควันระเบิดตอนตาย (เช่น NinjaSmoke_VFX)")]
        [SerializeField] private GameObject defeatEffectPrefab;
        [SerializeField] private Vector3 defeatEffectOffset = new Vector3(0f, 0.5f, 0f);

        [Header("Animation (ไม่บังคับ)")]
        [SerializeField] private Animator animator;
        [Tooltip("ชื่อ Parameter ใน Animator สำหรับเล่นท่าโดนโจมตี (รองรับทั้ง Trigger และ Bool)")]
        [SerializeField] private string hitAnimParam = "Hit";

        [Header("Death & Knockback (กระเด็นหมุนตัวก่อนระเบิดควัน)")]
        [Tooltip("แรงกระเด็นแนวแกน X (ถอยหลัง) และแกน Y (ดีดลอยขึ้น)")]
        [SerializeField] private Vector2 knockbackForce = new Vector2(6f, 7f);
        [Tooltip("แรงโน้มถ่วงดึงตัวนินจาร่วงลงระหว่างหมุนกระเด็น")]
        [SerializeField] private float fallGravity = -28f;
        [Tooltip("ความเร็วในการหมุนตัวกลางอากาศ (องศาต่อวินาที)")]
        [SerializeField] private float spinSpeed = 900f;
        [Tooltip("ระยะเวลาที่หมุนกระเด็นก่อนจะระเบิดควันหายไป (วินาที)")]
        [SerializeField] private float spinDurationBeforeExplode = 0.5f;

        [Header("Facing & Rotation (การหันหน้าเฉียง)")]
        [Tooltip("มุมหันแกน Y (90 = หันข้างตรง, 120-135 = หันเฉียงเข้าหากล้อง)")]
        [SerializeField] private float facingYAngle = 125f;
        [Tooltip("มุมก้มตัวเฉียงลงขณะร่อน (0 = ตัวตรง)")]
        [SerializeField] private float glideTiltAngle = 20f;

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
        [SerializeField] private Vector3 contactOffset = Vector3.zero;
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

            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            var playerCtrl = FindFirstObjectByType<PlayerController>();
            if (playerCtrl != null) _player = playerCtrl.transform;

            Flip(-1f, false);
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

                Flip(_glideDirection, true);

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

                bool isGliding = (_state == State.GlidingPhase1 || _state == State.GlidingPhase2);
                Flip(_glideDirection, isGliding);
            }
        }

        private void Flip(float direction, bool isGliding)
        {
            float yRotation = direction < 0 ? -facingYAngle : facingYAngle;
            float xRotation = isGliding ? glideTiltAngle : 0f;
            transform.rotation = Quaternion.Euler(xRotation, yRotation, 0f);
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

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayHitEnemy();
            }

            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, transform.position + hitEffectOffset, Quaternion.identity);
            }

            PlayHitAnimation();

            _currentHealth -= amount;
            if (_currentHealth <= 0)
            {
                _state = State.Defeated;
                StopAllCoroutines();
                StartCoroutine(DieSpinKnockbackRoutine());
            }
        }

        private void PlayHitAnimation()
        {
            if (animator == null || string.IsNullOrEmpty(hitAnimParam)) return;

            foreach (var param in animator.parameters)
            {
                if (param.name != hitAnimParam) continue;

                if (param.type == AnimatorControllerParameterType.Trigger)
                    animator.SetTrigger(hitAnimParam);
                else if (param.type == AnimatorControllerParameterType.Bool)
                    animator.SetBool(hitAnimParam, true);
                break;
            }
        }

        private IEnumerator DieSpinKnockbackRoutine()
        {
            float knockbackDirX = _glideDirection != 0f ? -_glideDirection : 1f;
            if (_player != null)
            {
                knockbackDirX = transform.position.x >= _player.position.x ? 1f : -1f;
            }

            Vector3 velocity = new Vector3(knockbackDirX * knockbackForce.x, knockbackForce.y, 0f);

            float elapsed = 0f;
            while (elapsed < spinDurationBeforeExplode)
            {
                elapsed += Time.deltaTime;

                velocity.y += fallGravity * Time.deltaTime;
                transform.position += velocity * Time.deltaTime;

                transform.Rotate(Vector3.forward, -knockbackDirX * spinSpeed * Time.deltaTime, Space.World);

                yield return null;
            }

            if (defeatEffectPrefab != null)
            {
                Instantiate(defeatEffectPrefab, transform.position + defeatEffectOffset, Quaternion.identity);
            }

            Destroy(gameObject);
        }

        private void CheckContactDamage()
        {
            if (_state == State.Defeated || _contactTimer > 0f) return;

            Collider[] hits = Physics.OverlapSphere(transform.position + contactOffset, contactRadius, playerMask);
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
            Gizmos.DrawWireSphere(transform.position + contactOffset, contactRadius);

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
