using RescueRangers.Player;
using UnityEngine;

namespace RescueRangers.Hazards
{
    public class CactusHazard : MonoBehaviour
    {
        [Header("Hazard Settings")]
        [SerializeField] private int damageAmount = 1;
        [SerializeField] private bool destroyOnTouch = false;

        private void OnTriggerEnter(Collider other)
        {
            CheckAndDamage(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            CheckAndDamage(collision.gameObject);
        }

        private void CheckAndDamage(GameObject targetObj)
        {
            if (targetObj.CompareTag("Player"))
            {
                var playerHealth = targetObj.GetComponentInParent<PlayerHealth>();
                if (playerHealth == null)
                {
                    playerHealth = targetObj.GetComponent<PlayerHealth>();
                }

                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(damageAmount);

                    if (destroyOnTouch)
                    {
                        Destroy(gameObject);
                    }
                }
            }
        }
    }
}
