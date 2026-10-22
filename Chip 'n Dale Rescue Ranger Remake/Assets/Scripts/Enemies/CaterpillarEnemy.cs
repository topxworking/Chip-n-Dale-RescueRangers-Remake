using System.Collections;
using UnityEngine;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class CaterpillarEnemy : MonoBehaviour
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

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private GameObject defeatEffect;

        private Rigidbody _rb;
        private bool _isFacingRight = false;
        private bool _isShaking = false;
        private int _health = 1;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            _rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
            _rb.useGravity = true;
        }

        private void Start()
        {
            if (animator != null)
            {
                animator.SetBool("IsWalking", true);
                animator.SetBool("IsShaking", false);
            }
        }

        private void FixedUpdate()
        {
            if (_isShaking) return;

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

            bool isGroundAhead = Physics.Raycast(edgeCheckPoint.position, Vector3.down, checkDistance, groundMask);

            bool isWallAhead = Physics.Raycast(wallCheckPoint.position, Vector3.right * direction, checkDistance, groundMask);

            if (!isGroundAhead || isWallAhead)
            {
                StartCoroutine(ShakeHeadAndTurnRoutine());
            }
        }

        private IEnumerator ShakeHeadAndTurnRoutine()
        {
            _isShaking = true;
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f); // หยุดเดิน

            if (animator != null)
            {
                animator.SetBool("IsWalking", false);
                animator.SetBool("IsShaking", true);
            }

            yield return new WaitForSeconds(shakeHeadDuration);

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

            transform.Rotate(0f, 180f, 0f, Space.World);
        }

        public void TakeDamage(int damage)
        {
            _health -= damage;
            if (_health <= 0)
            {
                if (defeatEffect != null) Instantiate(defeatEffect, transform.position, Quaternion.identity);
                Destroy(gameObject);
            }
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
        }
    }
}