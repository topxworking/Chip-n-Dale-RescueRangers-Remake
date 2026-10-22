using UnityEngine;
using System.Collections;
using RescueRangers.Core;
using RescueRangers.Player;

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

        [Header("Health")]
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private float stunDuration = 2f;
        [SerializeField] private GameObject defeatEffectPrefab;

        [Header("Detection")]
        [SerializeField] private float detectionRadius = 5f;
        [SerializeField] private LayerMask playerMask;

        [Header("Charge")]
        [SerializeField] private float chargeSpeed = 7f;

        [Header("Off-Screen Despawn")]
        [SerializeField] private float offScreenMargin = 0.15f;

        [Header("Contact Damage")]
        [SerializeField] private float contactRadius = 0.9f;
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactDamageInterval = 1f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask oneWayPlatformMask;
        [SerializeField] private float groundCheckDistance = 0.5f;
        [SerializeField] private float gravity = -40f;
        [SerializeField] private float raycastOriginOffset = 0.5f;

        [Header("Climbing")]
        [SerializeField] private LayerMask throwableMask;
        [SerializeField] private float climbCheckDistance = 0.6f;
        [SerializeField] private float maxClimbHeight = 1.5f;
        [SerializeField] private float climbDuration = 0.15f;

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

            LayerMask combineMask = groundMask | oneWayPlatformMask;

            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, totalRayDistance, combineMask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            bool isGrounded = false;

            float footY = transform.position.y;
            if (_collider != null)
            {
                footY = _collider.bounds.min.y;
            }

            foreach (var hit in hits)
            {
                bool isOneWay = ((1 << hit.collider.gameObject.layer) & oneWayPlatformMask) != 0;

                if (isOneWay)
                {
                    if (footY < hit.point.y - 0.2f)
                    {
                        continue;
                    }
                }

                if (_velocityY <= 0f)
                {
                    _velocityY = 0f;
                    transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
                    isGrounded = true;
                    break;
                }
            }

            if (!isGrounded)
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
            Vector3 forwardRayOrigin = transform.position + (Vector3.up * 0.2f);

            if (Physics.Raycast(forwardRayOrigin, moveDirection, out RaycastHit hit, climbCheckDistance, throwableMask, QueryTriggerInteraction.Ignore))
            {
                Vector3 topRayOrigin = new Vector3(hit.point.x + (_chargeDirection * 0.35f), transform.position.y + maxClimbHeight, transform.position.z);

                if (Physics.Raycast(topRayOrigin, Vector3.down, out RaycastHit topHit, maxClimbHeight + 0.5f, throwableMask, QueryTriggerInteraction.Ignore))
                {
                    Vector3 targetPos = new Vector3(hit.point.x + (_chargeDirection * 0.45f), topHit.point.y, transform.position.z);
                    StartCoroutine(ClimbRoutine(targetPos));
                    return;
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

        private IEnumerator ClimbRoutine(Vector3 targetPos)
        {
            _isClimbing = true;

            Vector3 startPos = transform.position;
            float timeElapsed = 0f;

            while (timeElapsed < climbDuration)
            {
                if (_state == State.Defeated || _state == State.Stunned)
                {
                    _isClimbing = false;
                    yield break;
                }

                timeElapsed += Time.deltaTime;
                float t = timeElapsed / climbDuration;

                Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
                currentPos.y += Mathf.Sin(t * Mathf.PI) * 0.4f;

                transform.position = currentPos;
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
                UpdateAnimation();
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
            Gizmos.DrawWireSphere(transform.position, contactRadius);

            Gizmos.color = Color.green;
            Vector3 origin = transform.position + (Vector3.up * raycastOriginOffset);
            Gizmos.DrawLine(origin, origin + (Vector3.down * (groundCheckDistance + raycastOriginOffset)));

            Gizmos.color = Color.cyan;
            Vector3 forwardRayOrigin = transform.position + (Vector3.up * 0.2f);
            float dir = _chargeDirection != 0 ? _chargeDirection : 1f;
            Gizmos.DrawLine(forwardRayOrigin, forwardRayOrigin + (Vector3.right * dir * climbCheckDistance));
        }
    }
}