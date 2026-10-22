using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace RescueRangers.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        public static int GlobalLives = 3;
        public static Vector3 CheckpointPosition;
        public static bool HasCheckpoint = false;

        public static int GlobalStars = 0;
        public static int GlobalFlowers = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticDataOnPlay()
        {
            HasCheckpoint = false;
            GlobalStars = 0;
            GlobalFlowers = 0;
        }

        [Header("Health Settings")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invincibleDuration = 1.2f;
        [SerializeField] private int startingLives = 2;

        [Header("Visual Effects")]
        [SerializeField] private float blinkInterval = 0.1f;
        [SerializeField] private GameObject deathEffectPrefab;

        [Header("Respawn & Game Over")]
        [SerializeField] private Transform currentSpawnPoint;
        [SerializeField] private float delayBeforeFade = 1f;
        [SerializeField] private string gameOverSceneName = "GameOver";

        [Header("UI Fade Transition")]
        [SerializeField] private Image blackFadeImage;
        [SerializeField] private float fadeDuration = 1f;

        [Header("Out of Bounds")]
        [SerializeField] private bool dieWhenFallOffScreen = true;
        [SerializeField] private float bottomMargin = -0.1f;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public int CurrentLives => GlobalLives;

        private int _invincibilitySources;
        public bool IsInvincible => _invincibilitySources > 0;
        public bool IsDead { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action OnPlayerDied;
        public event Action<int> OnLivesChanged;

        private Renderer[] _renderers;
        private PlayerController _controller;

        private void Awake()
        {
            if (!HasCheckpoint)
            {
                GlobalLives = startingLives;
                if (currentSpawnPoint != null) SetSpawnPoint(currentSpawnPoint);
            }

            CurrentHealth = maxHealth;

            if (HasCheckpoint)
            {
                var charCtrl = GetComponent<CharacterController>();
                if (charCtrl != null) charCtrl.enabled = false;
                transform.position = CheckpointPosition;
                if (charCtrl != null) charCtrl.enabled = true;
            }

            _renderers = GetComponentsInChildren<Renderer>();
            _controller = GetComponent<PlayerController>();

            if (blackFadeImage != null)
            {
                Color c = blackFadeImage.color;
                c.a = 1f;
                blackFadeImage.color = c;
                blackFadeImage.gameObject.SetActive(true);
            }
        }

        private IEnumerator Start()
        {
            var cam = Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>();
            if (cam != null) cam.SnapToTarget();

            if (blackFadeImage != null)
            {
                yield return StartCoroutine(FadeRoutine(1f, 0f));
            }

            yield return null;

            if (RescueRangers.UI.UIManager.Instance != null)
            {
                RescueRangers.UI.UIManager.Instance.SetStar(GlobalStars);
                RescueRangers.UI.UIManager.Instance.SetFlower(GlobalFlowers);
            }
        }

        private void Update()
        {
            if (IsDead || !dieWhenFallOffScreen) return;

            if (Camera.main != null)
            {
                Vector3 viewportPos = Camera.main.WorldToViewportPoint(transform.position);
                if (viewportPos.y < bottomMargin)
                {
                    CurrentHealth = 0;
                    OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

                    if (_controller != null) _controller.enabled = false;

                    StartCoroutine(DeathAndRespawnRoutine());
                }
            }
        }

        public void TakeDamage(int amount)
        {
            if (IsInvincible || IsDead || CurrentHealth <= 0) return;

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayPlayerHurt();
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0)
            {
                StartCoroutine(DeathAndRespawnRoutine());
            }
            else
            {
                if (_controller != null) _controller.ApplyKnockback();
                StartCoroutine(InvincibilityFrames(invincibleDuration));
            }
        }

        public void Heal(int amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void SetSpawnPoint(Transform newSpawnPoint)
        {
            currentSpawnPoint = newSpawnPoint;
            CheckpointPosition = newSpawnPoint.position;
            HasCheckpoint = true;
        }

        private IEnumerator DeathAndRespawnRoutine()
        {
            IsDead = true;
            OnPlayerDied?.Invoke();

            GlobalLives--;
            OnLivesChanged?.Invoke(GlobalLives);

            if (_controller != null) _controller.enabled = false;
            foreach (var r in _renderers) if (r != null) r.enabled = false;

            if (deathEffectPrefab != null) Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);

            yield return new WaitForSeconds(delayBeforeFade);

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                yield return StartCoroutine(FadeRoutine(0f, 1f));
            }

            if (GlobalLives < 0)
            {
                GlobalLives = startingLives;
                HasCheckpoint = false;
                GlobalStars = 0;
                GlobalFlowers = 0;

                if (!string.IsNullOrEmpty(gameOverSceneName))
                    SceneManager.LoadScene(gameOverSceneName);

                yield break;
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private IEnumerator FadeRoutine(float startAlpha, float endAlpha)
        {
            float elapsed = 0f;
            Color color = blackFadeImage.color;
            color.a = startAlpha;
            blackFadeImage.color = color;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                color.a = Mathf.Lerp(startAlpha, endAlpha, elapsed / fadeDuration);
                blackFadeImage.color = color;
                yield return null;
            }

            color.a = endAlpha;
            blackFadeImage.color = color;
            if (endAlpha <= 0f) blackFadeImage.gameObject.SetActive(false);
        }

        public void GrantInvincibility(float duration) => StartCoroutine(InvincibilityFrames(duration));

        private IEnumerator InvincibilityFrames(float duration)
        {
            _invincibilitySources++;
            float elapsed = 0f;
            bool isVisible = true;

            while (elapsed < duration)
            {
                isVisible = !isVisible;
                foreach (var r in _renderers) if (r != null) r.enabled = isVisible;

                float waitTime = Mathf.Min(blinkInterval, duration - elapsed);
                yield return new WaitForSeconds(waitTime);
                elapsed += waitTime;
            }

            foreach (var r in _renderers) if (r != null) r.enabled = true;
            _invincibilitySources--;
        }
    }
}
