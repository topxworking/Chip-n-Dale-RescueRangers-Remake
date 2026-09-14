using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class RobotDogEnemy : MonoBehaviour, IDamageable
    {
        private enum State { Idle, Charging, Stunned, Defeated }

        [Header("Health")]
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private float stunDuration = 2f;
        [SerializeField] private GameObject defeatEffectPrefab;

        [Header("Detection (ยืนนิ่งรอจนกว่าจะเจอผู้เล่น)")]
        [SerializeField] private float detectionRadius = 5f;
        [SerializeField] private LayerMask playerMask;

        [Header("Charge (พุ่งตรงไปทิศผู้เล่น ไม่มีกำหนดเวลา)")]
        [SerializeField] private float chargeSpeed = 7f;

        [Header("Off-Screen Despawn (หลุดจอแล้วลบทิ้ง)")]
        [SerializeField] private float offScreenMargin = 0.15f;

        [Header("Contact Damage (ชนผู้เล่นแล้วเสียหัวใจ)")]
        [SerializeField] private float contactRadius = 0.9f;
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactDamageInterval = 1f;

        [Header("Ground Check (ยืน/เดินเกาะพื้น)")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float groundCheckDistance = 0.5f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float raycastOriginOffset = 0.5f;

        [Header("Climbing (ปีนกล่อง)")]
        [SerializeField] private float climbCheckDistance = 0.6f;
        [SerializeField] private float maxClimbHeight = 1.5f;

        private Collider _collider;
        private State _state = State.Idle;
        private float _chargeDirection;
        private float _stateTimer;
        private float _contactTimer;
        private float _velocityY;
        private int _currentHealth;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
            _currentHealth = maxHealth;
        }

        private void Update()
        {
            if (_state == State.Defeated) return;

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

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, totalRayDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                _velocityY = 0f;
                transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
            }
            else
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
        }

        private void DoCharge()
        {
            Vector3 moveDirection = Vector3.right * _chargeDirection;

            // ตรวจจับสิ่งกีดขวาง (กล่อง) ด้านหน้า
            Vector3 forwardRayOrigin = transform.position + (Vector3.up * 0.2f);
            if (Physics.Raycast(forwardRayOrigin, moveDirection, out RaycastHit hit, climbCheckDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                // ถ้าชนขอบกล่อง ยิง Raycast จากด้านบนเพื่อหาความสูงของกล่อง
                Vector3 topRayOrigin = new Vector3(hit.point.x + (_chargeDirection * 0.1f), transform.position.y + maxClimbHeight, transform.position.z);

                if (Physics.Raycast(topRayOrigin, Vector3.down, out RaycastHit topHit, maxClimbHeight, groundMask, QueryTriggerInteraction.Ignore))
                {
                    // Snap ตำแหน่ง Y ขึ้นไปบนกล่อง (สร้างพฤติกรรมเดินปีนขึ้น)
                    transform.position = new Vector3(transform.position.x, topHit.point.y, transform.position.z);
                }
            }

            transform.position += moveDirection * chargeSpeed * Time.deltaTime;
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
            if (_stateTimer <= 0f) _state = State.Idle;
        }

        public void TakeDamage(int amount)
        {
            if (_state == State.Defeated) return;

            _currentHealth -= amount;

            if (_currentHealth <= 0)
            {
                _state = State.Defeated;
                if (defeatEffectPrefab != null)
                    Instantiate(defeatEffectPrefab, transform.position, Quaternion.identity);
                gameObject.SetActive(false);
            }
            else
            {
                _state = State.Stunned;
                _stateTimer = stunDuration;
            }
        }

        private void CheckContactDamage()
        {
            if (_contactTimer > 0f) return;

            Collider[] hits = Physics.OverlapSphere(transform.position, contactRadius, playerMask);

            foreach (var hit in hits)
            {
                PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth == null) continue;

                playerHealth.TakeDamage(contactDamage);
                _contactTimer = contactDamageInterval;
                break;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, contactRadius);

            Gizmos.color = Color.green;
            Vector3 origin = transform.position + (Vector3.up * raycastOriginOffset);
            Gizmos.DrawLine(origin, origin + (Vector3.down * (groundCheckDistance + raycastOriginOffset)));

            // วาดเส้นสีฟ้าเพื่อแสดงระยะตรวจจับก่อนปีนกล่อง
            Gizmos.color = Color.cyan;
            Vector3 forwardRayOrigin = transform.position + (Vector3.up * 0.2f);
            float dir = _chargeDirection != 0 ? _chargeDirection : 1f;
            Gizmos.DrawLine(forwardRayOrigin, forwardRayOrigin + (Vector3.right * dir * climbCheckDistance));
        }
    }
}
