using UnityEngine;
using System.Collections;
using RescueRangers.Core;
using RescueRangers.Player;
using RescueRangers.Interactables;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class RobotDogEnemy : MonoBehaviour, IDamageable
    {
        private enum State { Idle, Charging, Stunned, Defeated }

        [Header("Animation & Model")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private bool faceRightByDefault = true;
        [Tooltip("ชื่อ Parameter ใน Animator สำหรับเล่นท่าตาย (รองรับทั้งแบบ Trigger และ Bool)")]
        [SerializeField] private string deathAnimParam = "Die";

        [Header("Health & Hit Effects")]
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private float stunDuration = 2f;
        [Tooltip("Particle ควันกระจายเล็กน้อยตอนโดนดาเมจ")]
        [SerializeField] private GameObject hitSmokeEffectPrefab;
        [SerializeField] private Vector3 hitSmokeOffset = new Vector3(0f, 0.5f, 0f);
        [Tooltip("Particle ระเบิดตอนตาย")]
        [SerializeField] private GameObject defeatEffectPrefab;
        [SerializeField] private Vector3 defeatEffectOffset = new Vector3(0f, 0.5f, 0f);

        [Header("Death & Knockback (กระเด็นและเล่นท่าตายก่อนระเบิด)")]
        [Tooltip("แรงกระเด็นแนวแกน X (ถอยหลัง) และแกน Y (ลอยขึ้น)")]
        [SerializeField] private Vector2 knockbackForce = new Vector2(6f, 8f);
        [Tooltip("ระยะเวลาที่นอนเล่นท่าตายอยู่บนพื้นหลังตกถึงพื้นแล้ว ก่อนจะระเบิด")]
        [SerializeField] private float restOnGroundDuration = 0.4f;

        [Header("Detection")]
        [SerializeField] private float detectionRadius = 5f;
        [SerializeField] private LayerMask playerMask;

        [Header("Charge")]
        [SerializeField] private float chargeSpeed = 7f;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        [Header("Contact Damage")]
        [SerializeField] private float contactRadius = 0.9f;
        [SerializeField] private Vector3 contactOffset = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactDamageInterval = 1f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask oneWayPlatformMask;
        [SerializeField] private float groundCheckDistance = 0.5f;
        [SerializeField] private float gravity = -40f;
        [SerializeField] private float raycastOriginOffset = 0.5f;

        [Header("Climbing (ปีนกล่องขึ้นตรงๆ)")]
        [SerializeField] private LayerMask throwableMask;
        [SerializeField] private float climbCheckDistance = 0.6f;
        [Tooltip("ความสูงสูงสุดที่ปีนได้ (ตั้งไว้ 2.8 - 3.0 เพื่อให้พ้นกล่องซ้อน 2 ชั้น)")]
        [SerializeField] private float maxClimbHeight = 2.8f;
        [Tooltip("ความเร็วในการไต่ขึ้นตรงๆ (หน่วยต่อวินาที)")]
        [SerializeField] private float climbVerticalSpeed = 10f;
        [Tooltip("เวลาในการก้าวข้ามขอบบนกล่องหลังจากไต่ถึงยอดแล้ว")]
        [SerializeField] private float stepOntoTopDuration = 0.08f;

        [Header("Audio (เสียงวิ่ง)")]
        [SerializeField] private AudioClip stepSound;
        [SerializeField] private float stepInterval = 0.15f;

        private Collider _collider;
        private State _state = State.Idle;
        private float _chargeDirection;
        private float _stateTimer;
        private float _contactTimer;
        private float _velocityY;
        private int _currentHealth;

        private bool _isClimbing = false;
        private bool _isGrounded = false;
        private float _stepTimer;

        private static readonly int IsChargingHash = Animator.StringToHash("IsCharging");

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
            _currentHealth = maxHealth;

            if (modelRoot == null) modelRoot = transform;
        }

        private void Start()
        {
            UpdateAnimation();
        }

        private void Update()
        {
            if (_state == State.Defeated) return;

            if (_isClimbing)
            {
                CheckContactDamage();
                _contactTimer -= Time.deltaTime;
                return;
            }

            ApplyGroundAndGravity();

            switch (_state)
            {
                case State.Idle:
                    DetectPlayer();
                    break;
                case State.Charging:
                    DoCharge();
                    CheckOffScreen();
                    break;
                case State.Stunned:
                    DoStunned();
                    break;
            }

            CheckContactDamage();
            _contactTimer -= Time.deltaTime;
        }

        private void ApplyGroundAndGravity()
        {
            Vector3 rayOrigin = transform.position + (Vector3.up * raycastOriginOffset);
            float totalRayDistance = groundCheckDistance + raycastOriginOffset;

            LayerMask combineMask = groundMask | oneWayPlatformMask | throwableMask;

            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, totalRayDistance, combineMask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            _isGrounded = false;

            float footY = _collider != null ? _collider.bounds.min.y : transform.position.y;

            foreach (var hit in hits)
            {
                if (hit.collider == _collider) continue;

                var box = hit.collider.GetComponentInParent<ThrowableBox>();
                var heavyBox = hit.collider.GetComponentInParent<HeavyThrowableBox>();
                if ((box != null && box.IsHeld) || (heavyBox != null && heavyBox.IsHeld)) continue;

                bool isOneWay = ((1 << hit.collider.gameObject.layer) & oneWayPlatformMask) != 0;
                if (isOneWay && footY < hit.point.y - 0.2f)
                {
                    continue;
                }

                if (_velocityY <= 0f)
                {
                    _velocityY = 0f;
                    transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
                    _isGrounded = true;
                    break;
                }
            }

            if (!_isGrounded)
            {
                _velocityY += gravity * Time.deltaTime;
                transform.position += Vector3.up * _velocityY * Time.deltaTime;
            }
        }

        private void DetectPlayer()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, playerMask);
            if (hits.Length == 0) return;

            _chargeDirection = Mathf.Sign(hits[0].transform.position.x - transform.position.x);
            _state = State.Charging;

            UpdateFacing();
            UpdateAnimation();
        }

        private void DoCharge()
        {
            Vector3 moveDirection = Vector3.right * _chargeDirection;
            Vector3 forwardRayOrigin = transform.position + (Vector3.up * 0.25f);

            if (Physics.Raycast(forwardRayOrigin, moveDirection, out RaycastHit hit, climbCheckDistance, throwableMask, QueryTriggerInteraction.Collide))
            {
                // ข้ามกล่องที่ผู้เล่นกำลังถืออยู่
                var box = hit.collider.GetComponentInParent<ThrowableBox>();
                var heavyBox = hit.collider.GetComponentInParent<HeavyThrowableBox>();
                bool isHeld = (box != null && box.IsHeld) || (heavyBox != null && heavyBox.IsHeld);

                if (!isHeld)
                {
                    float probeX = Mathf.Lerp(hit.point.x, hit.collider.bounds.center.x, 0.5f);
                    Vector3 topRayOrigin = new Vector3(probeX, transform.position.y + maxClimbHeight, transform.position.z);

                    if (Physics.Raycast(topRayOrigin, Vector3.down, out RaycastHit topHit, maxClimbHeight + 0.5f, throwableMask, QueryTriggerInteraction.Collide))
                    {
                        if (topHit.point.y > transform.position.y + 0.05f)
                        {
                            float landingX = hit.point.x + (_chargeDirection * 0.25f);
                            Vector3 targetPos = new Vector3(landingX, topHit.point.y, transform.position.z);
                            StartCoroutine(ClimbStraightUpRoutine(targetPos));
                            return;
                        }
                    }
                }
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                if (stepSound != null)
                {
                    AudioSource.PlayClipAtPoint(stepSound, transform.position);
                }
                _stepTimer = stepInterval;
            }

            transform.position += moveDirection * chargeSpeed * Time.deltaTime;
        }

        private IEnumerator ClimbStraightUpRoutine(Vector3 targetPos)
        {
            _isClimbing = true;

            Vector3 startPos = transform.position;
            float climbHeight = Mathf.Max(0.1f, targetPos.y - startPos.y);
            float verticalDuration = climbHeight / Mathf.Max(1f, climbVerticalSpeed);

            float elapsed = 0f;
            while (elapsed < verticalDuration)
            {
                if (_state == State.Defeated || _state == State.Stunned)
                {
                    _isClimbing = false;
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / verticalDuration);
                float currentY = Mathf.Lerp(startPos.y, targetPos.y, t);

                transform.position = new Vector3(startPos.x, currentY, startPos.z);
                yield return null;
            }

            transform.position = new Vector3(startPos.x, targetPos.y, startPos.z);

            // จังหวะที่ 2: ก้าวข้ามไปยืนบนกล่อง
            elapsed = 0f;
            float stepDuration = Mathf.Max(0.02f, stepOntoTopDuration);
            while (elapsed < stepDuration)
            {
                if (_state == State.Defeated || _state == State.Stunned)
                {
                    _isClimbing = false;
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / stepDuration);
                float currentX = Mathf.Lerp(startPos.x, targetPos.x, t);

                transform.position = new Vector3(currentX, targetPos.y, targetPos.z);
                yield return null;
            }

            transform.position = targetPos;
            _velocityY = 0f;
            _isClimbing = false;
        }

        private void CheckOffScreen()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 viewportPos = cam.WorldToViewportPoint(transform.position);
            bool offScreen = viewportPos.z < 0f
                || viewportPos.x < -offScreenMargin
                || viewportPos.x > 1f + offScreenMargin;

            if (offScreen)
            {
                Destroy(gameObject);
            }
        }

        private void DoStunned()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _state = State.Idle;
                UpdateAnimation();
            }
        }

        public void TakeDamage(int amount)
        {
            if (_state == State.Defeated) return;

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayHitEnemy();
            }

            if (hitSmokeEffectPrefab != null)
            {
                Instantiate(hitSmokeEffectPrefab, transform.position + hitSmokeOffset, Quaternion.identity);
            }

            _currentHealth -= amount;

            if (_currentHealth <= 0)
            {
                _state = State.Defeated;
                _isClimbing = false;
                StopAllCoroutines();
                StartCoroutine(DieKnockbackRoutine());
            }
            else
            {
                _state = State.Stunned;
                _stateTimer = stunDuration;
                UpdateAnimation();
            }
        }

        private IEnumerator DieKnockbackRoutine()
        {
            if (animator != null)
            {
                animator.SetBool(IsChargingHash, false);
                PlayDeathAnimation();
            }

            float knockbackDirX = _chargeDirection != 0f ? -_chargeDirection : -1f;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                knockbackDirX = transform.position.x >= player.transform.position.x ? 1f : -1f;
            }

            _velocityY = knockbackForce.y;
            _isGrounded = false;

            float elapsed = 0f;
            float maxAirTime = 2.5f;

            while (elapsed < maxAirTime)
            {
                elapsed += Time.deltaTime;

                transform.position += Vector3.right * knockbackDirX * knockbackForce.x * Time.deltaTime;
                ApplyGroundAndGravity();

                if (elapsed > 0.1f && _isGrounded)
                {
                    break;
                }

                yield return null;
            }

            if (restOnGroundDuration > 0f)
            {
                yield return new WaitForSeconds(restOnGroundDuration);
            }

            if (defeatEffectPrefab != null)
            {
                Instantiate(defeatEffectPrefab, transform.position + defeatEffectOffset, Quaternion.identity);
            }

            Destroy(gameObject);
        }

        private void PlayDeathAnimation()
        {
            if (animator == null || string.IsNullOrEmpty(deathAnimParam)) return;

            foreach (var param in animator.parameters)
            {
                if (param.name != deathAnimParam) continue;

                if (param.type == AnimatorControllerParameterType.Trigger)
                    animator.SetTrigger(deathAnimParam);
                else if (param.type == AnimatorControllerParameterType.Bool)
                    animator.SetBool(deathAnimParam, true);
                break;
            }
        }

        private void CheckContactDamage()
        {
            if (_state == State.Defeated || _contactTimer > 0f) return;

            Vector3 center = GetContactCenter();
            Collider[] hits = Physics.OverlapSphere(center, contactRadius, playerMask);

            foreach (var hit in hits)
            {
                PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth == null) continue;

                playerHealth.TakeDamage(contactDamage);
                _contactTimer = contactDamageInterval;
                break;
            }
        }

        private Vector3 GetContactCenter()
        {
            float dir = _chargeDirection != 0f ? _chargeDirection : (faceRightByDefault ? 1f : -1f);
            return transform.position + new Vector3(contactOffset.x * dir, contactOffset.y, contactOffset.z);
        }

        private void UpdateAnimation()
        {
            if (animator == null) return;
            bool isCharging = _state == State.Charging;
            animator.SetBool(IsChargingHash, isCharging);
        }

        private void UpdateFacing()
        {
            if (modelRoot == null) return;
            bool facingRightNow = _chargeDirection > 0f;
            float yRotation = facingRightNow == faceRightByDefault ? 0f : 180f;
            modelRoot.localRotation = Quaternion.Euler(0f, yRotation, 0f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(GetContactCenter(), contactRadius);

            Gizmos.color = Color.green;
            Vector3 origin = transform.position + (Vector3.up * raycastOriginOffset);
            Gizmos.DrawLine(origin, origin + (Vector3.down * (groundCheckDistance + raycastOriginOffset)));

            Gizmos.color = Color.cyan;
            Vector3 forwardRayOrigin = transform.position + (Vector3.up * 0.25f);
            float dir = _chargeDirection != 0 ? _chargeDirection : 1f;
            Gizmos.DrawLine(forwardRayOrigin, forwardRayOrigin + (Vector3.right * dir * climbCheckDistance));

            Gizmos.color = Color.yellow;
            Vector3 probeTop = forwardRayOrigin + (Vector3.right * dir * (climbCheckDistance + 0.25f)) + (Vector3.up * maxClimbHeight);
            Gizmos.DrawLine(probeTop, probeTop + Vector3.down * maxClimbHeight);
        }
    }
}
