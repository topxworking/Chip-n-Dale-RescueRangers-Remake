using UnityEngine;
using RescueRangers.Core;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(EnemyController))]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private float stunDurationOnHit = 0.5f;
        [SerializeField] private int scoreOnDefeat = 50;
        [SerializeField] private GameObject deathEffectPrefab;

        private int _currentHealth;
        private EnemyController _controller;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _controller = GetComponent<EnemyController>();
        }

        public void TakeDamage(int amount)
        {
            _currentHealth -= amount;

            if (_currentHealth <= 0)
            {
                Die();
            }
            else
            {
                _controller.Stun(stunDurationOnHit);
            }
        }

        private void Die()
        {
            GameManager.Instance?.AddScore(scoreOnDefeat);

            if (deathEffectPrefab != null)
                Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);

            Destroy(gameObject);
        }
    }
}
