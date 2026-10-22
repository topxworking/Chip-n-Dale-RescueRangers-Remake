using UnityEngine;
using RescueRangers.Player;

namespace RescueRangers.Enemies.Bosses
{
    [RequireComponent(typeof(Collider))]
    public class LightningProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 8f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float lifetime = 4f;
        [SerializeField] private GameObject hitEffectPrefab;

        private Vector3 _moveDirection;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        public void Fire(Vector3 direction)
        {
            _moveDirection = direction.normalized;
            Destroy(gameObject, lifetime);
        }

        private void Update()
        {
            transform.position += _moveDirection * speed * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
            if (playerHealth == null) playerHealth = other.GetComponentInParent<PlayerHealth>();

            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage);
                if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
                Destroy(gameObject);
            }
            else if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
                Destroy(gameObject);
            }
        }
    }
}
