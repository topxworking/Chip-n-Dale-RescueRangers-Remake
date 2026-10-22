using RescueRangers.Player;
using UnityEngine;

namespace RescueRangers.Hazards
{
    [RequireComponent(typeof(Collider))]
    public class ElectricSparkHazard : MonoBehaviour
    {
        [Header("Damage Settings")]
        [SerializeField] private int damageAmount = 1;

        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float travelDistance = 3f;
        [SerializeField] private bool startMovingRight = true;

        private Vector3 _startPos;
        private int _direction;

        private void Awake()
        {
            _startPos = transform.position;
            _direction = startMovingRight ? 1 : -1;

            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            float leftBound = _startPos.x - travelDistance;
            float rightBound = _startPos.x + travelDistance;

            transform.Translate(Vector3.right * _direction * moveSpeed * Time.deltaTime);

            if (transform.position.x >= rightBound)
            {
                transform.position = new Vector3(rightBound, transform.position.y, transform.position.z);
                _direction = -1;
            }
            else if (transform.position.x <= leftBound)
            {
                transform.position = new Vector3(leftBound, transform.position.y, transform.position.z);
                _direction = 1;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                var playerHealth = other.GetComponentInParent<PlayerHealth>();
                if (playerHealth == null)
                {
                    playerHealth = other.GetComponent<PlayerHealth>();
                }

                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(damageAmount);
                }
            }
        }

        private void OnDrawGizmos()
        {
            Vector3 center = Application.isPlaying ? _startPos : transform.position;
            Vector3 left = center + Vector3.left * travelDistance;
            Vector3 right = center + Vector3.right * travelDistance;

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(left, right);

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(left, 0.15f);
            Gizmos.DrawSphere(right, 0.15f);
        }
    }
}
