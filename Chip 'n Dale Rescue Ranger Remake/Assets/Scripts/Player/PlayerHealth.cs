using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace RescueRangers.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        public static int GlobalLives = -1;
        public static int GlobalHealth = -1;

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
            GlobalHealth = -1;
            GlobalLives = -1;
        }

        [Header("Health Settings")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invincibleDuration = 1.2f;
        [SerializeField] private int startingLives = 2;

        [Header("Death Animation & Audio Timing")]
        [Tooltip("ชื่อ Parameter ใน Animator สำหรับเล่นท่าตาย (รองรับทั้ง Trigger และ Bool)")]
        [SerializeField] private string deathAnimParam = "Die";
        [Tooltip("ระยะเวลาหลังจากเสียงโดนโจมตี ก่อนจะหยุด BGM และเล่นเสียงตอนตาย (วินาที)")]
        [SerializeField] private float delayBeforeDeathSound = 0.35f;
        [Tooltip("ซ่อนโมเดลตัวละครหลังจากเล่นท่าตายจบ (ก่อนเฟดจอดำ)")]
        [SerializeField] private bool hideModelAfterDeathAnim = false;

        [Header("Visual Effects")]
        [SerializeField] private float blinkInterval = 0.1f;
        [SerializeField] private GameObject deathEffectPrefab;

        [Tooltip("Material สีขาวล้วนสำหรับใช้ตอนโดนตี")]
        [SerializeField] private Material whiteFlashMaterial;

        [Header("Respawn & Game Over")]
        [SerializeField] private Transform currentSpawnPoint;
        [SerializeField] private float delayBeforeFade = 1.5f;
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
        public bool IsCheatInvincible { get; set; }
        public bool IsInvincible => _invincibilitySources > 0 || IsCheatInvincible;
        public bool IsDead { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action OnPlayerDied;
        public event Action<int> OnLivesChanged;

        private Renderer[] _renderers;
        private PlayerController _controller;

        private Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();

        private void Awake()
        {
            if (GlobalLives == -1) GlobalLives = startingLives;
            if (GlobalHealth == -1) GlobalHealth = maxHealth;

            CurrentHealth = GlobalHealth;

            if (!HasCheckpoint)
            {
                if (currentSpawnPoint != null) SetSpawnPoint(currentSpawnPoint);
            }

            _controller = GetComponent<PlayerController>();

            List<Renderer> validRenderers = new List<Renderer>();
            Renderer[] allRenderers = GetComponentsInChildren<Renderer>();

            foreach (var r in allRenderers)
            {
                if (r is ParticleSystemRenderer || r.GetComponent<ParticleSystem>() != null) continue;
                validRenderers.Add(r);
                _originalMaterials[r] = r.sharedMaterials;
            }

            _renderers = validRenderers.ToArray();

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                Color c = blackFadeImage.color;
                c.a = 1f;
                blackFadeImage.color = c;
            }
        }

        private IEnumerator Start()
        {
            if (HasCheckpoint)
            {
                var charCtrl = GetComponent<CharacterController>();
                if (charCtrl != null) charCtrl.enabled = false;

                transform.position = CheckpointPosition;
                Physics.SyncTransforms();

                if (charCtrl != null) charCtrl.enabled = true;
            }

            var cam = Camera.main != null
                ? Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>()
                : FindFirstObjectByType<RescueRangers.CameraSystem.GameCameraController>();

            if (cam != null)
            {
                cam.SetTarget(transform);
                cam.SnapToWarpTarget();
            }

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                yield return StartCoroutine(FadeRoutine(1f, 0f));
            }

            yield return null;

            if (RescueRangers.UI.UIManager.Instance != null)
            {
                RescueRangers.UI.UIManager.Instance.SetStar(GlobalStars);
                RescueRangers.UI.UIManager.Instance.SetFlower(GlobalFlowers);
            }

            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnLivesChanged?.Invoke(GlobalLives);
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
                    GlobalHealth = 0;
                    OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

                    if (RescueRangers.Audio.AudioManager.Instance != null)
                    {
                        RescueRangers.Audio.AudioManager.Instance.StopMusic();
                        RescueRangers.Audio.AudioManager.Instance.PlayPlayerFall();
                    }

                    var cam = Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>();
                    if (cam != null)
                    {
                        cam.AddShake(0.2f, 0.3f);
                    }

                    if (_controller != null) _controller.enabled = false;

                    StartCoroutine(DeathAndRespawnRoutine(true));
                }
            }
        }

        public void TakeDamage(int amount)
        {
            if (IsInvincible || IsDead || CurrentHealth <= 0) return;

            if (RescueRangers.Core.GameFeelManager.Instance != null)
            {
                RescueRangers.Core.GameFeelManager.Instance.HitStop(0.1f);
            }

            var cam = Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>();
            if (cam != null)
            {
                cam.AddShake(0.2f, 0.3f);
            }

            // เล่นเสียงตอนโดนโจมตีก่อนเสมอ (ทั้งกรณีรอดและกรณีตาย)
            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayPlayerHurt();
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            GlobalHealth = CurrentHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0)
            {
                StartCoroutine(DeathAndRespawnRoutine(false));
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
            GlobalHealth = CurrentHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void AddLife(int amount = 1)
        {
            if (IsDead) return;
            GlobalLives += amount;
            OnLivesChanged?.Invoke(GlobalLives);
        }

        public void SetSpawnPoint(Transform newSpawnPoint)
        {
            currentSpawnPoint = newSpawnPoint;
            CheckpointPosition = newSpawnPoint.position;
            HasCheckpoint = true;
        }

        private IEnumerator DeathAndRespawnRoutine(bool isFall)
        {
            IsDead = true;
            OnPlayerDied?.Invoke();

            GlobalLives--;
            OnLivesChanged?.Invoke(GlobalLives);

            if (isFall)
            {
                if (_controller != null) _controller.enabled = false;
                foreach (var r in _renderers) if (r != null) r.enabled = false;

                yield return new WaitForSeconds(delayBeforeFade);
            }
            else
            {
                foreach (var r in _renderers) if (r != null) r.enabled = true;

                if (_controller != null)
                {
                    _controller.enabled = true;
                    _controller.PrepareForDeathFall();

                    float fallWait = 0f;
                    while (!_controller.IsGrounded && fallWait < 3f)
                    {
                        if (dieWhenFallOffScreen && Camera.main != null)
                        {
                            Vector3 vp = Camera.main.WorldToViewportPoint(transform.position);
                            if (vp.y < bottomMargin) break;
                        }

                        fallWait += Time.deltaTime;
                        yield return null;
                    }

                    _controller.TriggerDeathAnimation(deathAnimParam);
                    _controller.enabled = false;
                }

                float soundWait = Mathf.Max(0f, delayBeforeDeathSound);
                if (soundWait > 0f)
                {
                    yield return new WaitForSeconds(soundWait);
                }

                if (RescueRangers.Audio.AudioManager.Instance != null)
                {
                    RescueRangers.Audio.AudioManager.Instance.StopMusic();
                    RescueRangers.Audio.AudioManager.Instance.PlayPlayerFall();
                }

                float remainingWait = Mathf.Max(0f, delayBeforeFade - soundWait);
                if (remainingWait > 0f)
                {
                    yield return new WaitForSeconds(remainingWait);
                }

                if (hideModelAfterDeathAnim)
                {
                    foreach (var r in _renderers) if (r != null) r.enabled = false;
                }

                if (deathEffectPrefab != null)
                {
                    Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
                }
            }

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                yield return StartCoroutine(FadeRoutine(0f, 1f));
            }

            if (GlobalLives < 0)
            {
                GlobalLives = -1;
                GlobalHealth = -1;
                HasCheckpoint = false;
                GlobalStars = 0;
                GlobalFlowers = 0;

                if (!string.IsNullOrEmpty(gameOverSceneName))
                    SceneManager.LoadScene(gameOverSceneName);

                yield break;
            }

            GlobalHealth = maxHealth;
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
            bool isFlashedWhite = true;

            while (elapsed < duration)
            {
                isFlashedWhite = !isFlashedWhite;

                foreach (var r in _renderers)
                {
                    if (r != null && _originalMaterials.ContainsKey(r))
                    {
                        if (isFlashedWhite && whiteFlashMaterial != null)
                        {
                            Material[] flashMats = new Material[r.sharedMaterials.Length];
                            for (int i = 0; i < flashMats.Length; i++) flashMats[i] = whiteFlashMaterial;
                            r.sharedMaterials = flashMats;
                        }
                        else
                        {
                            r.sharedMaterials = _originalMaterials[r];
                        }
                    }
                }

                float waitTime = Mathf.Min(blinkInterval, duration - elapsed);
                yield return new WaitForSeconds(waitTime);
                elapsed += waitTime;
            }

            foreach (var r in _renderers)
            {
                if (r != null && _originalMaterials.ContainsKey(r))
                {
                    r.sharedMaterials = _originalMaterials[r];
                }
            }

            _invincibilitySources--;
        }
    }
}
