using System;
using UnityEngine;

namespace RescueRangers.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Settings")]
        [SerializeField] private int startingLives = 3;
        [SerializeField] private int maxHP = 3;

        public int Score { get; private set; }
        public int Lives { get; private set; }
        public int CurrentHP { get; private set; }
        public int MaxHP => maxHP;
        public bool IsPaused { get; private set; }

        public event Action<int> OnScoreChanged;
        public event Action<int> OnLivesChanged;
        public event Action<int> OnHPChanged;
        public event Action<bool> OnPausedChanged;
        public event Action OnGameOver;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Lives = startingLives;
            CurrentHP = maxHP;
        }

        public void AddScore(int amount)
        {
            Score += amount;
            OnScoreChanged?.Invoke(Score);
        }

        public void TakeDamage(int amount)
        {
            CurrentHP = Mathf.Max(0, CurrentHP - amount);
            OnHPChanged?.Invoke(CurrentHP);

            if (CurrentHP <= 0)
            {
                LoseLife();
            }
        }

        public void Heal(int amount)
        {
            CurrentHP = Mathf.Min(maxHP, CurrentHP + amount);
            OnHPChanged?.Invoke(CurrentHP);
        }

        public void LoseLife()
        {
            Lives = Mathf.Max(0, Lives - 1);
            OnLivesChanged?.Invoke(Lives);

            if (Lives <= 0)
            {
                OnGameOver?.Invoke();
            }
            else
            {
                CurrentHP = maxHP;
                OnHPChanged?.Invoke(CurrentHP);
            }
        }

        public void AddLife(int amount = 1)
        {
            Lives += amount;
            OnLivesChanged?.Invoke(Lives);
        }

        public void TogglePause()
        {
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
            OnPausedChanged?.Invoke(IsPaused);
        }

        public void ResetGame()
        {
            Score = 0;
            Lives = startingLives;
            CurrentHP = maxHP;

            OnScoreChanged?.Invoke(Score);
            OnLivesChanged?.Invoke(Lives);
            OnHPChanged?.Invoke(CurrentHP);
        }
    }
}
