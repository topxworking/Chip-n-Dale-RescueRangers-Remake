using System;
using UnityEngine;

namespace RescueRangers.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invincibleDuration = 1.2f;
        [SerializeField] private int startingLives = 3;

        public int CurrentHealth { get; private set; }
        public int CurrentLives { get; private set; }
        public bool IsInvincible { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action OnPlayerDied;
        public event Action<int> OnLivesChanged;

        private void Awake()
        {
            CurrentHealth = maxHealth;
            CurrentLives = startingLives;
        }

        public void TakeDamage(int amount)
        {
            if (IsInvincible || CurrentHealth <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0) HandleDeath();
            else StartCoroutine(InvincibilityFrames());
        }

        public void Heal(int amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void HandleDeath()
        {
            CurrentLives--;
            OnLivesChanged?.Invoke(CurrentLives);
            OnPlayerDied?.Invoke();
        }

        public void RespawnReset()
        {
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private System.Collections.IEnumerator InvincibilityFrames()
        {
            IsInvincible = true;
            yield return new WaitForSeconds(invincibleDuration);
            IsInvincible = false;
        }
    }
}
