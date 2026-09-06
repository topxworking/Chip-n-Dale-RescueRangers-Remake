using UnityEngine;
using UnityEngine.AI;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyController : MonoBehaviour
    {
        private enum State { Patrol, Chase, Attack, Stunned }

        [Header("Patrol")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolSpeed = 1.8f;
        [SerializeField] private float waitTimeAtPoint = 1.5f;

        [Header("Detection")]
        [SerializeField] private float detectionRadius = 5f;
        [SerializeField] private float loseSightRadius = 8f;
        [SerializeField] private LayerMask playerMask;

        [Header("Chase / Attack")]
        [SerializeField] private float chaseSpeed = 3.5f;
        [SerializeField] private float attackRange = 1f;
        [SerializeField] private float attackCooldown = 1f;
        [SerializeField] private int attackDamage = 1;

        private NavMeshAgent _agent;
        private State _state = State.Patrol;
        private int _currentPatrolIndex;
        private float _waitTimer;
        private float _attackTimer;
        private Transform _target;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = patrolSpeed;
        }

        private void Start()
        {
            if (patrolPoints != null && patrolPoints.Length > 0)
                _agent.SetDestination(patrolPoints[0].position);
        }

        private void Update()
        {
            if (_state == State.Stunned) return;

            DetectPlayer();

            switch (_state)
            {
                case State.Patrol: DoPatrol(); break;
                case State.Chase: DoChase(); break;
                case State.Attack: DoAttack(); break;
            }
        }

        private void DetectPlayer()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position,
                _state == State.Chase ? loseSightRadius : detectionRadius, playerMask);

            if (hits.Length > 0)
            {
                _target = hits[0].transform;
                if (_state != State.Attack) _state = State.Chase;
            }
            else if (_state == State.Chase)
            {
                _state = State.Patrol;
                _agent.speed = patrolSpeed;
                _target = null;
            }
        }

        private void DoPatrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;

            if (!_agent.pathPending && _agent.remainingDistance < 0.3f)
            {
                _waitTimer += Time.deltaTime;
                if (_waitTimer >= waitTimeAtPoint)
                {
                    _waitTimer = 0f;
                    _currentPatrolIndex = (_currentPatrolIndex + 1) % patrolPoints.Length;
                    _agent.SetDestination(patrolPoints[_currentPatrolIndex].position);
                }
            }
        }

        private void DoChase()
        {
            if (_target == null) { _state = State.Patrol; return; }

            _agent.speed = chaseSpeed;
            _agent.SetDestination(_target.position);

            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist <= attackRange) _state = State.Attack;
        }

        private void DoAttack()
        {
            if (_target == null) { _state = State.Patrol; return; }

            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist > attackRange) { _state = State.Chase; return; }

            _agent.SetDestination(transform.position);
            _attackTimer += Time.deltaTime;

            if (_attackTimer >= attackCooldown)
            {
                _attackTimer = 0f;
                if (_target.TryGetComponent(out RescueRangers.Player.PlayerHealth health))
                    health.TakeDamage(attackDamage);
            }
        }

        public void Stun(float duration)
        {
            StopAllCoroutines();
            StartCoroutine(StunRoutine(duration));
        }

        private System.Collections.IEnumerator StunRoutine(float duration)
        {
            _state = State.Stunned;
            _agent.isStopped = true;
            yield return new WaitForSeconds(duration);
            _agent.isStopped = false;
            _state = State.Patrol;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
