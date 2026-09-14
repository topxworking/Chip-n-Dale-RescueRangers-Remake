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
        public int MaxHealth => maxHealth;
        public int CurrentLives { get; private set; }

        private int _invincibilitySources;
        public bool IsInvincible => _invincibilitySources > 0;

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
            if (IsInvincible || CurrentHealth <= 0)
            {
                Debug.Log($"[PlayerHealth] '{name}' โดนดาเมจ {amount} แต่ถูกเพิกเฉย " +
                    $"(IsInvincible={IsInvincible}, CurrentHealth={CurrentHealth})", this);
                return;
            }

            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            Debug.Log($"[PlayerHealth] '{name}' โดนดาเมจ {amount} -> เลือดจาก {previousHealth} เหลือ {CurrentHealth}/{maxHealth}", this);

            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0) HandleDeath();
            else StartCoroutine(InvincibilityFrames(invincibleDuration));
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

        public void GrantInvincibility(float duration) => StartCoroutine(InvincibilityFrames(duration));

        private System.Collections.IEnumerator InvincibilityFrames(float duration)
        {
            _invincibilitySources++;
            yield return new WaitForSeconds(duration);
            _invincibilitySources--;
        }
    }
}
