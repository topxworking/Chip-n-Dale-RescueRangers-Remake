using System;
using UnityEngine;

namespace RescueRangers.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private int startingLives = 3;

        public int Score { get; private set; }
        public int Lives { get; private set; }
        public bool IsPaused { get; private set; }

        public event Action<int> OnScoreChanged;
        public event Action<int> OnLivesChanged;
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
        }

        public void AddScore(int amount)
        {
            Score += amount;
            OnScoreChanged?.Invoke(Score);
        }

        public void LoseLife()
        {
            Lives = Mathf.Max(0, Lives - 1);
            OnLivesChanged?.Invoke(Lives);

            if (Lives <= 0) OnGameOver?.Invoke();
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
            OnScoreChanged?.Invoke(Score);
            OnLivesChanged?.Invoke(Lives);
        }
    }
}
