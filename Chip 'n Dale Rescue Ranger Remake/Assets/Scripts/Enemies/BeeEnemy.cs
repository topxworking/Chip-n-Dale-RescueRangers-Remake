using UnityEngine;

namespace RescueRangers.Enemies
{
    public class BeeEnemy : MonoBehaviour
    {
        private enum State { Idle, FlyingHorizontal, Diving }

        [Header("Animation & Model")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private float flipSmoothSpeed = 15f;

        [Header("Idle Hover Settings")]
        [SerializeField] private float hoverSpeed = 3f;
        [SerializeField] private float hoverHeight = 0.5f;

        [Header("Phase 1: Horizontal Fly")]
        [SerializeField] private float activationRange = 10f;
        [SerializeField] private float horizontalSpeed = 4f;

        [Header("Phase 2: Dive")]
        [SerializeField] private float diveRange = 5f;
        [SerializeField] private float diveSpeed = 6f;
        [SerializeField] private float diveAngle = 20f;

        private Transform _player;
        private Vector3 _startPos;
        private State _currentState = State.Idle;
        private float _facingDirection = 1f;

        private void Start()
        {
            _startPos = transform.position;
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) _player = playerObj.transform;
        }

        private void Update()
        {
            if (_player == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, _player.position);

            if (_currentState == State.Idle)
            {
                if (distanceToPlayer <= diveRange)
                {
                    ActivateDive();
                }
                else if (distanceToPlayer <= activationRange)
                {
                    _currentState = State.FlyingHorizontal;
                    _facingDirection = Mathf.Sign(_player.position.x - transform.position.x);
                }
            }
            else if (_currentState == State.FlyingHorizontal)
            {
                if (distanceToPlayer <= diveRange)
                {
                    ActivateDive();
                }
            }

            switch (_currentState)
            {
                case State.Idle:
                    Hover();
                    break;
                case State.FlyingHorizontal:
                    FlyHorizontal();
                    break;
                case State.Diving:
                    Dive();
                    break;
            }

            UpdateFacing();
        }

        private void ActivateDive()
        {
            _currentState = State.Diving;
            _facingDirection = Mathf.Sign(_player.position.x - transform.position.x);
        }

        private void Hover()
        {
            float newY = _startPos.y + Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);

            _facingDirection = Mathf.Sign(_player.position.x - transform.position.x);
        }

        private void FlyHorizontal()
        {
            transform.position += new Vector3(_facingDirection, 0, 0) * horizontalSpeed * Time.deltaTime;
        }

        private void Dive()
        {
            float angleRad = diveAngle * Mathf.Deg2Rad;
            Vector3 diveDirection = new Vector3(_facingDirection * Mathf.Cos(angleRad), -Mathf.Sin(angleRad), 0).normalized;

            transform.position += diveDirection * diveSpeed * Time.deltaTime;
        }

        private void UpdateFacing()
        {
            if (modelRoot != null)
            {
                float targetY = _facingDirection == 1 ? 90f : -90f;
                Quaternion targetRotation = Quaternion.Euler(0f, targetY, 0f);
                modelRoot.localRotation = Quaternion.Slerp(modelRoot.localRotation, targetRotation, flipSmoothSpeed * Time.deltaTime);
            }
            else
            {
                Vector3 scale = transform.localScale;
                scale.x = _facingDirection * Mathf.Abs(scale.x);
                transform.localScale = scale;
            }
        }

        public void TakeDamage()
        {
            Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                var playerHealth = other.GetComponentInParent<Player.PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(1);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, activationRange);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, diveRange);
        }
    }
}
