using RescueRangers.Core;
using RescueRangers.Enemies;
using RescueRangers.Enemies.Bosses;
using RescueRangers.Player;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace RescueRangers.Items
{
    public class ZipperCompanion : MonoBehaviour
    {
        private enum State { Spawning, Hovering, Attacking, Returning }

        [Header("Animation & Model")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private bool faceRightByDefault = true;
        [SerializeField] private float flipSmoothSpeed = 15f;

        [Header("Spawn")]
        [SerializeField] private float spawnDelay = 0.5f;
        [SerializeField] private float spawnBounceHeight = 1.5f;

        [Header("Hover")]
        [SerializeField] private Vector3 hoverOffset = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private float hoverBobHeight = 0.15f;
        [SerializeField] private float hoverBobSpeed = 3f;
        [SerializeField] private float followSmoothTime = 0.1f;

        [Header("Detection & Attack")]
        [SerializeField] private float detectionRadius = 6f;
        [SerializeField] private float attackSpeed = 12f;
        [SerializeField] private float attackHitRadius = 0.5f;
        [SerializeField] private LayerMask enemyMask;
        [SerializeField] private int attackDamage = 99;

        [Header("Duration & Audio")]
        [SerializeField] private float activeDuration = 8f;
        [SerializeField] private float expiringThreshold = 3f;

        private Transform _player;
        private PlayerHealth _playerHealth;
        private PlayerController _playerController;

        private State _state = State.Hovering;
        private Vector3 _followVelocity;
        private Collider _currentTarget;

        private float _durationTimer;
        private float _spawnTimer;
        private Vector3 _spawnBobOrigin;

        private Vector3 _lastPosition;
        private static readonly int IsFlyingHash = Animator.StringToHash("IsFlying");

        private bool _hasPlayedExpiringBgm;
        private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();

        private void Awake()
        {
            foreach (var col in GetComponentsInChildren<Collider>())
                col.isTrigger = true;

            if (TryGetComponent(out Rigidbody rb))
                rb.isKinematic = true;

            if (modelRoot == null) modelRoot = transform;
        }

        public void Activate(Transform player)
        {
            _player = player;
            _playerHealth = player.GetComponentInParent<PlayerHealth>();
            _playerController = player.GetComponentInParent<PlayerController>();

            _durationTimer = activeDuration;
            _spawnTimer = spawnDelay;
            _state = State.Spawning;
            _currentTarget = null;
            _hitTargets.Clear();
            _spawnBobOrigin = transform.position;
            _lastPosition = transform.position;
            _hasPlayedExpiringBgm = false;

            gameObject.SetActive(true);

            if (animator != null)
                animator.SetBool(IsFlyingHash, true);

            if (_playerHealth != null)
                _playerHealth.GrantInvincibility(activeDuration);

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayZipperBGM();
            }
        }

        private void Update()
        {
            if (_player == null) return;

            UpdateFacingDirection();

            if (_state != State.Spawning)
            {
                _durationTimer -= Time.deltaTime;

                if (!_hasPlayedExpiringBgm && _durationTimer <= expiringThreshold && _durationTimer > 0)
                {
                    _hasPlayedExpiringBgm = true;
                    if (RescueRangers.Audio.AudioManager.Instance != null)
                    {
                        RescueRangers.Audio.AudioManager.Instance.PlayZipperExpiringBGM();
                    }
                }
            }

            if (_durationTimer <= 0f && _state == State.Hovering)
            {
                if (animator != null) animator.SetBool(IsFlyingHash, false);

                if (RescueRangers.Audio.AudioManager.Instance != null)
                {
                    RescueRangers.Audio.AudioManager.Instance.ResumeDefaultBGM();
                }

                gameObject.SetActive(false);
                return;
            }

            switch (_state)
            {
                case State.Spawning:
                    DoSpawning();
                    break;
                case State.Hovering:
                    DoHover();
                    DetectEnemy();
                    break;
                case State.Attacking:
                    DoAttack();
                    break;
                case State.Returning:
                    DoReturn();
                    break;
            }
        }

        private void UpdateFacingDirection()
        {
            bool isMovingRight = true;
            bool shouldUpdateRotation = false;

            if (_state == State.Attacking)
            {
                Vector3 moveDirection = transform.position - _lastPosition;
                if (Mathf.Abs(moveDirection.x) > 0.01f)
                {
                    isMovingRight = moveDirection.x > 0f;
                    shouldUpdateRotation = true;
                }
            }
            else
            {
                if (_playerController != null)
                {
                    isMovingRight = _playerController.FacingDirection.x > 0f;
                    shouldUpdateRotation = true;
                }
            }

            if (shouldUpdateRotation)
            {
                float targetY = isMovingRight == faceRightByDefault ? 90f : -90f;
                Quaternion targetRotation = Quaternion.Euler(0f, targetY, 0f);
                modelRoot.localRotation = Quaternion.Slerp(modelRoot.localRotation, targetRotation, flipSmoothSpeed * Time.deltaTime);
            }

            _lastPosition = transform.position;
        }

        private void DoSpawning()
        {
            _spawnTimer -= Time.deltaTime;
            float progress = 1f - (_spawnTimer / spawnDelay);
            float bounceOffset = Mathf.Sin(progress * Mathf.PI) * spawnBounceHeight;
            transform.position = _spawnBobOrigin + Vector3.up * bounceOffset;

            if (_spawnTimer <= 0f) _state = State.Returning;
        }

        private void DoHover()
        {
            float bob = Mathf.Sin(Time.time * hoverBobSpeed) * hoverBobHeight;
            Vector3 targetPos = _player.position + hoverOffset + Vector3.up * bob;
            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref _followVelocity, followSmoothTime);
        }

        private void DetectEnemy()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius, enemyMask);
            if (hits.Length == 0) return;

            Collider nearest = null;
            float nearestDist = float.MaxValue;

            foreach (var hit in hits)
            {
                if (!IsTargetValid(hit, out _)) continue;

                float dist = Vector3.Distance(transform.position, hit.bounds.center);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = hit;
                }
            }

            if (nearest == null) return;
            _currentTarget = nearest;
            _state = State.Attacking;
        }

        private void DoAttack()
        {
            if (!IsTargetValid(_currentTarget, out IDamageable damageable))
            {
                _currentTarget = null;
                _state = State.Returning;
                return;
            }

            Vector3 targetCenter = _currentTarget.bounds.center;
            transform.position = Vector3.MoveTowards(transform.position, targetCenter, attackSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetCenter) <= attackHitRadius)
            {
                damageable.TakeDamage(attackDamage);

                if (_currentTarget.GetComponentInParent<OwlBoss>() == null &&
                    _currentTarget.GetComponentInParent<Zone0Boss>() == null)
                {
                    _hitTargets.Add(damageable);
                }

                _currentTarget = null;
                _state = State.Returning;
            }
        }

        private bool IsTargetValid(Collider target, out IDamageable damageable)
        {
            damageable = null;
            if (target == null || !target.enabled || !target.gameObject.activeInHierarchy)
                return false;

            damageable = target.GetComponent<IDamageable>();
            if (damageable == null) damageable = target.GetComponentInParent<IDamageable>();
            if (damageable == null || _hitTargets.Contains(damageable))
                return false;

            if (damageable is MonoBehaviour mb)
            {
                var type = mb.GetType();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

                var stateField = type.GetField("_state", flags);
                if (stateField != null)
                {
                    string stateName = stateField.GetValue(mb)?.ToString();
                    if (stateName == "Defeated" || stateName == "Dead" || stateName == "Dying")
                        return false;
                }

                var deadField = type.GetField("_isDead", flags) ?? type.GetField("isDead", flags);
                if (deadField != null && deadField.FieldType == typeof(bool) && (bool)deadField.GetValue(mb))
                    return false;

                var hpField = type.GetField("_currentHealth", flags) ?? type.GetField("currentHealth", flags);
                if (hpField != null && hpField.FieldType == typeof(int) && (int)hpField.GetValue(mb) <= 0)
                    return false;
            }

            return true;
        }

        private void DoReturn()
        {
            Vector3 targetPos = _player.position + hoverOffset;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, attackSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPos) < 0.2f)
                _state = State.Hovering;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
