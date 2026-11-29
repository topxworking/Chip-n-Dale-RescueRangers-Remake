using System.Collections;
using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;
using RescueRangers.Interactables;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class CaterpillarEnemy : MonoBehaviour, IDamageable
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 2f;
        [Tooltip("เวลาที่หยุดส่ายหัวก่อนหันกลับ")]
        [SerializeField] private float shakeHeadDuration = 1.5f;

        [Header("Detection Setup")]
        [Tooltip("จุดที่ใช้ยิงเลเซอร์เช็คพื้นหลุม (ควรวางไว้ด้านหน้าเท้าของหนอน)")]
        [SerializeField] private Transform edgeCheckPoint;
        [Tooltip("จุดที่ใช้ยิงเลเซอร์เช็คกำแพง (ควรวางไว้ด้านหน้าสุดของหนอน)")]
        [SerializeField] private Transform wallCheckPoint;
        [SerializeField] private float checkDistance = 0.5f;
        [SerializeField] private LayerMask groundMask;

        [Header("Contact Damage")]
        [SerializeField] private float contactRadius = 0.7f;
        [SerializeField] private Vector3 contactOffset = Vector3.zero;
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactDamageInterval = 1f;
        [SerializeField] private LayerMask playerMask;

        [Header("Death & Knockback (กระเด็นตกพื้นหงายท้องก่อนตาย)")]
        [Tooltip("แรงกระเด็นแนวแกน X (ถอยหลัง) และแกน Y (ลอยขึ้น)")]
        [SerializeField] private Vector2 knockbackForce = new Vector2(4f, 6f);
        [Tooltip("ระยะเวลาที่นอนหงายท้องอยู่บนพื้นหลังจากตกถึงพื้นแล้ว ก่อนจะระเบิดเป็น Particle")]
        [SerializeField] private float restOnGroundDuration = 0.25f;
        [Tooltip("ยกโมเดลขึ้นเล็กน้อยตอนหงายท้อง (ป้องกันตัวจมพื้นหาก Pivot อยู่ใต้เท้า)")]
        [SerializeField] private float upsideDownYOffset = 0.4f;

        [Header("References & Effects")]
        [Tooltip("ลาก GameObject ลูกที่เป็นตัวโมเดล 3D มาใส่ (ห้ามใส่ตัวแม่ที่มี BoxCollider)")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Animator animator;
        [Tooltip("ชื่อ Parameter ใน Animator สำหรับเล่นท่าโดนโจมตี (รองรับทั้ง Trigger และ Bool)")]
        [SerializeField] private string hitAnimParam = "Hit";
        [Tooltip("Particle เอฟเฟกต์ตอนโดนโจมตี")]
        [SerializeField] private GameObject hitEffect;
        [Tooltip("ปรับตำแหน่งจุดเกิด Particle ตอนโดนโจมตี")]
        [SerializeField] private Vector3 hitEffectOffset = new Vector3(0f, 0.4f, 0f);
        [Tooltip("Particle เอฟเฟกต์ตอนตาย")]
        [SerializeField] private GameObject defeatEffect;
        [Tooltip("ปรับตำแหน่งจุดเกิด Particle ตอนตาย (ค่า Y ยิ่งน้อยยิ่งอยู่ต่ำติดพื้น)")]
        [SerializeField] private Vector3 defeatEffectOffset = new Vector3(0f, 0.15f, 0f);

        private Rigidbody _rb;
        private Collider _col;
        private bool _isFacingRight = false;
        private bool _isShaking = false;
        private bool _isDead = false;
        private int _health = 1;
        private float _contactTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();

            _rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
            _rb.useGravity = true;
        }

        private void Start()
        {
            IgnorePlayerPhysicsCollision();

            if (animator != null)
            {
                animator.SetBool("IsWalking", true);
                animator.SetBool("IsShaking", false);
            }
        }

        private void IgnorePlayerPhysicsCollision()
        {
            if (_col == null) return;

            PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var player in players)
            {
                if (player == null) continue;
                foreach (var playerCol in player.GetComponentsInChildren<Collider>())
                {
                    if (playerCol != null)
                    {
                        Physics.IgnoreCollision(_col, playerCol, true);
                    }
                }
            }
        }

        private void Update()
        {
            if (_isDead) return;

            CheckContactDamage();
            if (_contactTimer > 0f) _contactTimer -= Time.deltaTime;
        }

        private void FixedUpdate()
        {
            if (_isDead) return;

            if (_isShaking)
            {
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
                return;
            }

            Move();
            CheckEdgesAndWalls();
        }

        private void Move()
        {
            float direction = _isFacingRight ? 1f : -1f;
            _rb.linearVelocity = new Vector3(direction * moveSpeed, _rb.linearVelocity.y, 0f);
        }

        private void CheckEdgesAndWalls()
        {
            float direction = _isFacingRight ? 1f : -1f;

            bool isGroundAhead = Physics.Raycast(edgeCheckPoint.position, Vector3.down, checkDistance, groundMask, QueryTriggerInteraction.Ignore);
            bool isWallAhead = false;

            if (Physics.Raycast(wallCheckPoint.position, Vector3.right * direction, out RaycastHit wallHit, checkDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                var box = wallHit.collider.GetComponentInParent<ThrowableBox>();
                var heavyBox = wallHit.collider.GetComponentInParent<HeavyThrowableBox>();

                bool isHeldBox = (box != null && box.IsHeld) || (heavyBox != null && heavyBox.IsHeld);
                if (!isHeldBox)
                {
                    isWallAhead = true;
                }
            }

            if (!isGroundAhead || isWallAhead)
            {
                StartCoroutine(ShakeHeadAndTurnRoutine());
            }
        }

        private IEnumerator ShakeHeadAndTurnRoutine()
        {
            _isShaking = true;
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);

            if (animator != null)
            {
                animator.SetBool("IsWalking", false);
                animator.SetBool("IsShaking", true);
            }

            yield return new WaitForSeconds(shakeHeadDuration);

            if (_isDead) yield break;

            Flip();

            if (animator != null)
            {
                animator.SetBool("IsShaking", false);
                animator.SetBool("IsWalking", true);
            }

            _isShaking = false;
        }

        private void Flip()
        {
            _isFacingRight = !_isFacingRight;

            if (modelRoot != null)
            {
                Vector3 modelScale = modelRoot.localScale;
                modelScale.x *= -1f;
                modelRoot.localScale = modelScale;
            }

            if (edgeCheckPoint != null && edgeCheckPoint.parent == transform)
            {
                Vector3 edgePos = edgeCheckPoint.localPosition;
                edgePos.x *= -1f;
                edgeCheckPoint.localPosition = edgePos;
            }

            if (wallCheckPoint != null && wallCheckPoint.parent == transform)
            {
                Vector3 wallPos = wallCheckPoint.localPosition;
                wallPos.x *= -1f;
                wallCheckPoint.localPosition = wallPos;
            }

            contactOffset.x *= -1f;
        }

        private void CheckContactDamage()
        {
            if (_isDead || _contactTimer > 0f) return;

            Vector3 center = transform.position + contactOffset;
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

        public void TakeDamage(int damage)
        {
            if (_isDead) return;

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayHitEnemy();
            }

            if (hitEffect != null)
            {
                Instantiate(hitEffect, transform.position + hitEffectOffset, Quaternion.identity);
            }

            PlayHitAnimation();

            _health -= damage;
            if (_health <= 0)
            {
                _isDead = true;
                StopAllCoroutines();
                StartCoroutine(DieKnockbackRoutine());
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

        private bool IsGrounded()
        {
            Vector3 origin = _col != null
                ? new Vector3(_col.bounds.center.x, _col.bounds.min.y + 0.08f, transform.position.z)
                : transform.position + Vector3.up * 0.1f;

            LayerMask mask = groundMask.value == 0 ? ~0 : groundMask;
            return Physics.Raycast(origin, Vector3.down, 0.18f, mask, QueryTriggerInteraction.Ignore);
        }

        private IEnumerator DieKnockbackRoutine()
        {
            if (animator != null)
            {
                animator.SetBool("IsWalking", false);
                animator.SetBool("IsShaking", false);
            }

            float knockbackDirX = _isFacingRight ? -1f : 1f;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                knockbackDirX = transform.position.x >= player.transform.position.x ? 1f : -1f;
            }

            _rb.linearVelocity = new Vector3(knockbackDirX * knockbackForce.x, knockbackForce.y, 0f);

            Quaternion startRot = modelRoot != null ? modelRoot.localRotation : Quaternion.identity;
            Quaternion targetUpsideDownRot = Quaternion.Euler(0f, 0f, 180f);

            Vector3 startLocalPos = modelRoot != null ? modelRoot.localPosition : Vector3.zero;
            Vector3 targetLocalPos = startLocalPos + Vector3.up * upsideDownYOffset;

            float elapsed = 0f;
            float flipDuration = 0.2f;
            float maxAirTime = 2.5f;

            while (elapsed < maxAirTime)
            {
                elapsed += Time.deltaTime;

                _rb.linearVelocity += Vector3.down * 25f * Time.deltaTime;

                if (modelRoot != null)
                {
                    float t = Mathf.Clamp01(elapsed / flipDuration);
                    modelRoot.localRotation = Quaternion.Slerp(startRot, targetUpsideDownRot, t);
                    modelRoot.localPosition = Vector3.Lerp(startLocalPos, targetLocalPos, t);
                }

                if (elapsed > 0.12f && _rb.linearVelocity.y <= 0.1f && IsGrounded())
                {
                    break;
                }

                yield return null;
            }

            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            if (modelRoot != null)
            {
                modelRoot.localRotation = targetUpsideDownRot;
                modelRoot.localPosition = targetLocalPos;
            }

            if (restOnGroundDuration > 0f)
            {
                yield return new WaitForSeconds(restOnGroundDuration);
            }

            if (defeatEffect != null)
            {
                Instantiate(defeatEffect, transform.position + defeatEffectOffset, Quaternion.identity);
            }

            Destroy(gameObject);
        }

        private void OnDrawGizmos()
        {
            if (edgeCheckPoint != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawRay(edgeCheckPoint.position, Vector3.down * checkDistance);
            }
            if (wallCheckPoint != null)
            {
                float direction = _isFacingRight ? 1f : -1f;
                Gizmos.color = Color.blue;
                Gizmos.DrawRay(wallCheckPoint.position, Vector3.right * direction * checkDistance);
            }

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position + contactOffset, contactRadius);
        }
    }
}
