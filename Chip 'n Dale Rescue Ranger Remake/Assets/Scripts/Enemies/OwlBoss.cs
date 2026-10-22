using UnityEngine;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class OwlBoss : MonoBehaviour, IDamageable
    {
        private enum State { Zigzag, Diving, Returning, Defeated }

        [Header("Health")]
        [SerializeField] private int maxHealth = 5;
        [SerializeField] private GameObject defeatEffectPrefab;

        [Header("Movement (Zigzag)")]
        [SerializeField] private float horizontalSpeed = 4f;
        [Tooltip("ความสูงของการบินขึ้นลง")]
        [SerializeField] private float verticalAmplitude = 1.5f;
        [Tooltip("ความเร็วในการบินขึ้นลง")]
        [SerializeField] private float verticalFrequency = 3f;
        [Tooltip("ระยะบินซ้าย-ขวา รวมทั้งหมด")]
        [SerializeField] private float movementWidth = 8f;

        [Header("Attack (Feather)")]
        [SerializeField] private GameObject featherPrefab;
        [SerializeField] private Transform featherSpawnPoint;
        [SerializeField] private float featherDropInterval = 2f;

        [Header("Attack (Dive)")]
        [SerializeField] private float diveSpeed = 12f;
        [SerializeField] private float returnSpeed = 6f;
        [Tooltip("พุ่งลงมาทุกๆ กี่วินาที")]
        [SerializeField] private float diveDelay = 5f;
        [Tooltip("ตำแหน่งแกน Y ของพื้น (ตั้งให้พอดีกับพื้นด่าน)")]
        [SerializeField] private float groundY = 0f;

        [Header("Contact Damage")]
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactRadius = 1.2f;
        [SerializeField] private LayerMask playerMask;

        private State _state = State.Zigzag;
        private int _currentHealth;
        private Vector3 _startPosition;
        private float _timeSinceStart;
        private float _featherTimer;
        private float _diveTimer;
        private float _moveDirection = 1f;
        private float _contactTimer;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _startPosition = transform.position;

            _featherTimer = featherDropInterval;
            _diveTimer = diveDelay;

            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_state == State.Defeated) return;

            switch (_state)
            {
                case State.Zigzag:
                    DoZigzag();
                    HandleAttacks();
                    break;
                case State.Diving:
                    DoDive();
                    break;
                case State.Returning:
                    DoReturn();
                    break;
            }

            CheckContactDamage();
            if (_contactTimer > 0) _contactTimer -= Time.deltaTime;
        }

        private void DoZigzag()
        {
            _timeSinceStart += Time.deltaTime;

            float newX = transform.position.x + (_moveDirection * horizontalSpeed * Time.deltaTime);
            if (Mathf.Abs(newX - _startPosition.x) > movementWidth / 2f)
            {
                _moveDirection *= -1f;
                newX = transform.position.x;
            }

            float newY = _startPosition.y + Mathf.Sin(_timeSinceStart * verticalFrequency) * verticalAmplitude;

            transform.position = new Vector3(newX, newY, transform.position.z);
        }

        private void HandleAttacks()
        {
            _featherTimer -= Time.deltaTime;
            if (_featherTimer <= 0f)
            {
                _featherTimer = featherDropInterval;
                DropFeather();
            }

            _diveTimer -= Time.deltaTime;
            if (_diveTimer <= 0f)
            {
                _state = State.Diving;
            }
        }

        private void DropFeather()
        {
            if (featherPrefab != null && featherSpawnPoint != null)
            {
                Instantiate(featherPrefab, featherSpawnPoint.position, Quaternion.identity);
            }
        }

        private void DoDive()
        {
            transform.position += Vector3.down * diveSpeed * Time.deltaTime;

            if (transform.position.y <= groundY)
            {
                _state = State.Returning;
            }
        }

        private void DoReturn()
        {
            Vector3 targetPos = new Vector3(transform.position.x, _startPosition.y, transform.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, returnSpeed * Time.deltaTime);

            if (Mathf.Abs(transform.position.y - _startPosition.y) < 0.1f)
            {
                _timeSinceStart = 0f;
                _diveTimer = diveDelay;
                _featherTimer = featherDropInterval;
                _state = State.Zigzag;
            }
        }

        public void TakeDamage(int amount)
        {
            if (_state == State.Defeated) return;

            _currentHealth -= amount;
            if (_currentHealth <= 0)
            {
                _state = State.Defeated;
                if (defeatEffectPrefab != null) Instantiate(defeatEffectPrefab, transform.position, Quaternion.identity);
                Destroy(gameObject);
            }
        }

        private void CheckContactDamage()
        {
            if (_contactTimer > 0f) return;
            Collider[] hits = Physics.OverlapSphere(transform.position, contactRadius, playerMask);
            foreach (var hit in hits)
            {
                var playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(contactDamage);
                    _contactTimer = 1f;
                    break;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, contactRadius);

            Gizmos.color = Color.yellow;
            Vector3 center = Application.isPlaying ? _startPosition : transform.position;
            Gizmos.DrawLine(center - Vector3.right * (movementWidth / 2f), center + Vector3.right * (movementWidth / 2f));

            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, new Vector3(transform.position.x, groundY, transform.position.z));
        }
    }
}
