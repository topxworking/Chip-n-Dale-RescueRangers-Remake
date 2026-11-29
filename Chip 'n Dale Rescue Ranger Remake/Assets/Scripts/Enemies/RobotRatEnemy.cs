using System.Collections;
using UnityEngine;
using RescueRangers.Player;
using RescueRangers.Core;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class RobotRatEnemy : MonoBehaviour, IDamageable
    {
        public enum MovementStyle { Walk, ContinuousBouncing }

        [Header("Animation & Model")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private bool startFacingRight = false;
        [SerializeField] private float flipSmoothSpeed = 15f;
        [Tooltip("ชื่อ Parameter ใน Animator สำหรับเล่นท่าตาย (รองรับทั้งแบบ Trigger และ Bool)")]
        [SerializeField] private string deathAnimParam = "Die";

        [Header("Effects")]
        [Tooltip("Particle ควันกระจายเล็กน้อยตอนโดนดาเมจ")]
        [SerializeField] private GameObject hitSmokeEffectPrefab;
        [SerializeField] private Vector3 hitSmokeOffset = new Vector3(0f, 0.5f, 0f);
        [Tooltip("Particle ระเบิดตอนตาย")]
        [SerializeField] private GameObject defeatEffectPrefab;
        [SerializeField] private Vector3 defeatEffectOffset = new Vector3(0f, 0.3f, 0f);

        [Header("Death & Knockback (กระเด็นและเล่นท่าตายก่อนระเบิด)")]
        [Tooltip("แรงกระเด็นแนวแกน X (ถอยหลัง) และแกน Y (ลอยขึ้น)")]
        [SerializeField] private Vector2 knockbackForce = new Vector2(6f, 8f);
        [Tooltip("ระยะเวลาที่นอนเล่นท่าตายอยู่บนพื้นหลังตกถึงพื้นแล้ว ก่อนจะระเบิด")]
        [SerializeField] private float restOnGroundDuration = 0.4f;

        [Header("Activation (ระบบตื่น)")]
        [SerializeField] private float activationRadius = 8f;
        [SerializeField] private LayerMask playerMask;

        [Header("Movement & Patrol Distance")]
        [SerializeField] private MovementStyle movementStyle = MovementStyle.Walk;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float patrolDistance = 5f;

        [Header("Ground Check & Gravity")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask oneWayPlatformMask;
        [SerializeField] private float groundCheckDistance = 0.5f;
        [SerializeField] private float raycastOriginOffset = 0.5f;
        [SerializeField] private float gravity = -40f;

        [Header("Jump Settings")]
        [Tooltip("แรงกระโดดปกติ (สำหรับโหมด Continuous Bouncing)")]
        [SerializeField] private float jumpForce = 12f;
        [SerializeField] private bool canJumpOnTrigger = true;
        [Tooltip("แรงกระโดดพิเศษเมื่อเหยียบ Jump Trigger")]
        [SerializeField] private float triggerJumpForce = 18f;

        [Header("Raycast Detection")]
        [SerializeField] private Transform wallCheck;
        [SerializeField] private float wallCheckDistance = 0.5f;
        [SerializeField] private LayerMask obstacleLayer;

        [Header("Contact Damage")]
        [SerializeField] private float contactRadius = 0.6f;
        [Tooltip("ปรับตำแหน่งจุดเช็กชนทำดาเมจ (ค่า Y = 0.5 จะอยู่กลางลำตัวพอดี)")]
        [SerializeField] private Vector3 contactOffset = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactDamageInterval = 1f;

        private Collider _collider;
        private Vector3 _velocity;
        private int _facingDirection;
        private bool _hasBeenActivated = false;
        private bool _isDead = false;
        private float _contactTimer;
        private bool _isGrounded;
        private Vector3 _startPosition;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;

            if (modelRoot == null) modelRoot = transform;
            _facingDirection = startFacingRight ? 1 : -1;
        }

        private void Start()
        {
            _startPosition = transform.position;
        }

        private void Update()
        {
            if (_isDead) return;

            ApplyGroundAndGravity();

            if (!_hasBeenActivated)
            {
                CheckActivation();
            }

            if (_hasBeenActivated)
            {
                _velocity.x = _facingDirection * moveSpeed;
                transform.position += Vector3.right * _velocity.x * Time.deltaTime;

                CheckWallAndPatrolBounds();
            }
            else
            {
                _velocity.x = 0f;
            }

            CheckContactDamage();
            _contactTimer -= Time.deltaTime;

            UpdateFacing();
            UpdateAnimation();
        }

        private void ApplyGroundAndGravity()
        {
            Vector3 rayOrigin = transform.position + (Vector3.up * raycastOriginOffset);
            float totalRayDistance = groundCheckDistance + raycastOriginOffset;
            LayerMask combinedMask = groundMask | oneWayPlatformMask;

            _isGrounded = false;

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, totalRayDistance, combinedMask, QueryTriggerInteraction.Ignore))
            {
                if (_velocity.y <= 0f)
                {
                    _isGrounded = true;
                    _velocity.y = 0f;
                    transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
                }
            }

            if (_isGrounded)
            {
                if (!_isDead && _hasBeenActivated && movementStyle == MovementStyle.ContinuousBouncing)
                {
                    _velocity.y = jumpForce;
                    _isGrounded = false;
                }
            }
            else
            {
                _velocity.y += gravity * Time.deltaTime;
                transform.position += Vector3.up * _velocity.y * Time.deltaTime;
            }
        }

        private void CheckActivation()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, activationRadius, playerMask);
            if (hits.Length > 0)
            {
                _hasBeenActivated = true;
                float diffX = hits[0].transform.position.x - transform.position.x;
                _facingDirection = diffX > 0 ? 1 : -1;
            }
        }

        private void CheckWallAndPatrolBounds()
        {
            if (wallCheck != null)
            {
                Vector3 origin = wallCheck.position;
                Vector3 direction = new Vector3(_facingDirection, 0f, 0f);

                if (Physics.Raycast(origin, direction, wallCheckDistance, obstacleLayer))
                {
                    _facingDirection *= -1;
                    return;
                }
            }

            if (patrolDistance > 0f)
            {
                Vector3 referencePos = Application.isPlaying ? _startPosition : transform.position;
                float distanceFromStart = transform.position.x - referencePos.x;

                if (_facingDirection == 1 && distanceFromStart >= patrolDistance)
                {
                    _facingDirection = -1;
                }
                else if (_facingDirection == -1 && Mathf.Abs(distanceFromStart) >= patrolDistance)
                {
                    _facingDirection = 1;
                }
            }
        }

        private void CheckContactDamage()
        {
            if (_isDead || _contactTimer > 0f) return;

            Collider[] hits = Physics.OverlapSphere(GetContactCenter(), contactRadius, playerMask);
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
            int dir = Application.isPlaying ? _facingDirection : (startFacingRight ? 1 : -1);
            return transform.position + new Vector3(contactOffset.x * dir, contactOffset.y, contactOffset.z);
        }

        private void UpdateFacing()
        {
            float targetY = _facingDirection == 1 ? 90f : -90f;
            Quaternion targetRotation = Quaternion.Euler(0f, targetY, 0f);
            modelRoot.localRotation = Quaternion.Slerp(modelRoot.localRotation, targetRotation, flipSmoothSpeed * Time.deltaTime);

            if (wallCheck != null)
            {
                Vector3 wallCheckLocalPos = wallCheck.localPosition;
                wallCheckLocalPos.x = Mathf.Abs(wallCheckLocalPos.x) * _facingDirection;
                wallCheck.localPosition = wallCheckLocalPos;
            }
        }

        private void UpdateAnimation()
        {
            if (animator == null) return;

            animator.SetFloat(SpeedHash, Mathf.Abs(_velocity.x));
            animator.SetBool(IsGroundedHash, _isGrounded);
        }

        public void TakeDamage(int damage)
        {
            if (_isDead) return;

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayHitEnemy();
            }

            if (hitSmokeEffectPrefab != null)
            {
                Instantiate(hitSmokeEffectPrefab, transform.position + hitSmokeOffset, Quaternion.identity);
            }

            _isDead = true;
            StopAllCoroutines();
            StartCoroutine(DieKnockbackRoutine());
        }

        private IEnumerator DieKnockbackRoutine()
        {
            if (animator != null)
            {
                animator.SetFloat(SpeedHash, 0f);
                PlayDeathAnimation();
            }

            float knockbackDirX = -_facingDirection;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                knockbackDirX = transform.position.x >= player.transform.position.x ? 1f : -1f;
            }

            _velocity.y = knockbackForce.y;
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

        private void OnTriggerEnter(Collider other)
        {
            if (_isDead) return;

            if (_hasBeenActivated && canJumpOnTrigger && movementStyle == MovementStyle.Walk && _isGrounded && other.CompareTag("EnemyJumpTrigger"))
            {
                _velocity.y = triggerJumpForce;
                _isGrounded = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, activationRadius);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(GetContactCenter(), contactRadius);

            Gizmos.color = Color.green;
            Vector3 origin = transform.position + (Vector3.up * raycastOriginOffset);
            Gizmos.DrawLine(origin, origin + (Vector3.down * (groundCheckDistance + raycastOriginOffset)));

            if (wallCheck != null)
            {
                Gizmos.color = Color.red;
                int gizmoFacing = Application.isPlaying ? _facingDirection : (startFacingRight ? 1 : -1);
                Vector3 direction = new Vector3(gizmoFacing, 0, 0);
                Gizmos.DrawLine(wallCheck.position, wallCheck.position + direction * wallCheckDistance);
            }

            if (patrolDistance > 0f)
            {
                Gizmos.color = Color.yellow;
                Vector3 centerPos = Application.isPlaying ? _startPosition : transform.position;
                Vector3 leftLimit = centerPos + Vector3.left * patrolDistance;
                Vector3 rightLimit = centerPos + Vector3.right * patrolDistance;

                Gizmos.DrawLine(leftLimit + Vector3.up * 0.5f, leftLimit + Vector3.down * 0.5f);
                Gizmos.DrawLine(rightLimit + Vector3.up * 0.5f, rightLimit + Vector3.down * 0.5f);
                Gizmos.DrawLine(leftLimit, rightLimit);
            }
        }
    }
}
