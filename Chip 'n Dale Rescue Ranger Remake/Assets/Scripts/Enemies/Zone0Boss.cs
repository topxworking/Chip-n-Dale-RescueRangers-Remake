using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RescueRangers.Player;

namespace RescueRangers.Enemies.Bosses
{
    public class Zone0Boss : MonoBehaviour
    {
        [Header("Boss Stats")]
        [SerializeField] private int maxHealth = 5;
        [SerializeField] private GameObject explosionPrefab;
        [Tooltip("เลื่อนตำแหน่ง VFX มาด้านหน้ากล้อง (ค่าติดลบ = เข้าใกล้กล้องมากขึ้น ป้องกันฉากหลังบัง)")]
        [SerializeField] private float vfxZOffset = -1.5f;
        [Tooltip("ระยะห่างแนวตั้งระหว่างจุดระเบิด บน - กลาง - ล่าง")]
        [SerializeField] private float explosionVerticalSpacing = 1.5f;
        [Tooltip("ระยะเวลาหน่วงระหว่างระเบิดแต่ละจุด (วินาที)")]
        [SerializeField] private float explosionStepDelay = 0.15f;

        [Header("Activation (ระบบตื่น)")]
        [Tooltip("ระยะห่างที่จะทำให้บอสเริ่มโจมตี")]
        [SerializeField] private float activationDistance = 12f;
        [Tooltip("เพลง BGM ตอนสู้กับบอส (ปล่อยว่างไว้หากใช้เพลงเดิมของด่าน)")]
        [SerializeField] private AudioClip bossBgmClip;

        [Header("I-Frames & Visuals (อมตะ & กระพริบ)")]
        [SerializeField] private float invulnerabilityDuration = 1.5f;
        [SerializeField] private Renderer[] bossRenderers;

        [Header("Lightning Attack & Charge VFX")]
        [SerializeField] private LightningProjectile lightningPrefab;
        [Tooltip("Prefab เอฟเฟกต์ชาร์จพลังก่อนยิง (BossCharge_VFX)")]
        [SerializeField] private GameObject chargeEffectPrefab;
        [Tooltip("ระยะเวลาชาร์จพลังก่อนปล่อยสายฟ้า (วินาที)")]
        [SerializeField] private float chargeDuration = 0.6f;
        [SerializeField] private Transform[] leftShootPoints;
        [SerializeField] private Transform[] rightShootPoints;
        [SerializeField] private float attackInterval = 2.5f;

        [Header("Hand Visuals (มือบอส)")]
        [SerializeField] private GameObject leftHandClosed;
        [SerializeField] private GameObject leftHandOpen;
        [SerializeField] private GameObject rightHandClosed;
        [SerializeField] private GameObject rightHandOpen;
        [SerializeField] private float handOpenDuration = 0.5f;

        [Header("Defeat & Scene Transition")]
        [Tooltip("เพลงที่จะเล่นตอนบอสตาย (ระบบจะรอจนเพลงเล่นจบก่อนเปลี่ยนฉาก)")]
        [SerializeField] private AudioClip defeatMusic;
        [SerializeField] private Image fadeOverlayImage;
        [SerializeField] private float fadeDuration = 1.5f;
        [SerializeField] private float delayBeforeFade = 1.0f;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private int _currentHealth;
        private bool _isDefeated;
        private float _attackTimer;
        private Transform _playerTarget;
        private bool _isInvulnerable;
        private bool _isActivated;

        public float InvulnerabilityDuration => invulnerabilityDuration;
        public bool IsInvulnerable => _isInvulnerable;
        public bool IsDefeated => _isDefeated;

        private void Start()
        {
            _currentHealth = maxHealth;
            _attackTimer = attackInterval;

            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _playerTarget = pc.transform;

            SetHandState(true, true);
        }

        private void Update()
        {
            if (_isDefeated || _playerTarget == null) return;

            if (!_isActivated)
            {
                if (Vector3.Distance(transform.position, _playerTarget.position) <= activationDistance)
                {
                    _isActivated = true;

                    if (bossBgmClip != null && RescueRangers.Audio.AudioManager.Instance != null)
                    {
                        RescueRangers.Audio.AudioManager.Instance.SetSceneBGM(bossBgmClip);
                    }
                }
                else
                {
                    return;
                }
            }

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                StartCoroutine(AttackRoutine());
                _attackTimer = attackInterval;
            }
        }

        private IEnumerator AttackRoutine()
        {
            if (lightningPrefab == null || _playerTarget == null) yield break;

            SetHandState(false, false);

            Transform leftPoint = (leftShootPoints != null && leftShootPoints.Length > 0)
                ? leftShootPoints[Random.Range(0, leftShootPoints.Length)]
                : null;

            Transform rightPoint = (rightShootPoints != null && rightShootPoints.Length > 0)
                ? rightShootPoints[Random.Range(0, rightShootPoints.Length)]
                : null;

            if (chargeEffectPrefab != null)
            {
                Vector3 zShift = new Vector3(0f, 0f, vfxZOffset);
                if (leftPoint != null) Instantiate(chargeEffectPrefab, leftPoint.position + zShift, Quaternion.identity);
                if (rightPoint != null) Instantiate(chargeEffectPrefab, rightPoint.position + zShift, Quaternion.identity);
            }

            yield return new WaitForSeconds(chargeDuration);

            if (_isDefeated || _playerTarget == null) yield break;

            if (leftPoint != null)
            {
                Vector3 dirToPlayerLeft = _playerTarget.position - leftPoint.position;
                LightningProjectile leftLightning = Instantiate(lightningPrefab, leftPoint.position, Quaternion.identity);
                leftLightning.Fire(dirToPlayerLeft);
            }

            if (rightPoint != null)
            {
                Vector3 dirToPlayerRight = _playerTarget.position - rightPoint.position;
                LightningProjectile rightLightning = Instantiate(lightningPrefab, rightPoint.position, Quaternion.identity);
                rightLightning.Fire(dirToPlayerRight);
            }

            yield return new WaitForSeconds(handOpenDuration);

            SetHandState(true, true);
        }

        private void SetHandState(bool leftClosed, bool rightClosed)
        {
            if (leftHandClosed != null) leftHandClosed.SetActive(leftClosed);
            if (leftHandOpen != null) leftHandOpen.SetActive(!leftClosed);

            if (rightHandClosed != null) rightHandClosed.SetActive(rightClosed);
            if (rightHandOpen != null) rightHandOpen.SetActive(!rightClosed);
        }

        public void TakeDamage(int amount)
        {
            if (_isDefeated || _isInvulnerable) return;

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayHitEnemy();
            }

            _currentHealth -= amount;
            Debug.Log($"HP {_currentHealth}/5");

            if (_currentHealth <= 0) Defeat();
            else StartCoroutine(DamageFlashRoutine());
        }

        private IEnumerator DamageFlashRoutine()
        {
            _isInvulnerable = true;
            float elapsed = 0f;
            bool isVisible = false;

            while (elapsed < invulnerabilityDuration)
            {
                foreach (var r in bossRenderers) if (r != null) r.enabled = isVisible;
                isVisible = !isVisible;
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }

            foreach (var r in bossRenderers) if (r != null) r.enabled = true;
            _isInvulnerable = false;
        }

        private void Defeat()
        {
            _isDefeated = true;
            StopAllCoroutines();

            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                pc.CanMove = false;
            }

            LightningProjectile[] activeLightnings = FindObjectsByType<LightningProjectile>(FindObjectsSortMode.None);
            foreach (var lightning in activeLightnings)
            {
                if (lightning != null) Destroy(lightning.gameObject);
            }

            SetHandState(true, true);

            StartCoroutine(DefeatSequenceRoutine());
        }

        private IEnumerator DefeatSequenceRoutine()
        {
            AudioSource[] allAudioSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            foreach (var audio in allAudioSources)
            {
                if (audio.loop && audio.isPlaying)
                {
                    audio.Stop();
                }
            }

            float remainingMusicTime = delayBeforeFade;
            if (defeatMusic != null)
            {
                AudioSource musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.clip = defeatMusic;
                musicSource.loop = false;
                musicSource.Play();
                remainingMusicTime = defeatMusic.length;
            }

            float[] yOffsets = { -explosionVerticalSpacing, 0f, explosionVerticalSpacing };
            var cam = Camera.main != null ? Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>() : null;

            for (int i = 0; i < yOffsets.Length; i++)
            {
                if (explosionPrefab != null)
                {
                    Vector3 spawnPos = transform.position + new Vector3(0f, yOffsets[i], vfxZOffset);
                    Instantiate(explosionPrefab, spawnPos, Quaternion.identity);
                }

                if (cam != null)
                {
                    cam.AddShake(0.35f, 0.3f);
                }

                if (i == yOffsets.Length - 1)
                {
                    foreach (var r in bossRenderers)
                    {
                        if (r != null) r.enabled = false;
                    }
                }

                if (i < yOffsets.Length - 1 && explosionStepDelay > 0f)
                {
                    yield return new WaitForSeconds(explosionStepDelay);
                    remainingMusicTime -= explosionStepDelay;
                }
            }

            if (remainingMusicTime > 0f)
            {
                yield return new WaitForSeconds(remainingMusicTime);
            }

            if (fadeOverlayImage != null)
            {
                fadeOverlayImage.gameObject.SetActive(true);
                float elapsed = 0f;
                Color startColor = fadeOverlayImage.color;
                startColor.a = 0f;
                fadeOverlayImage.color = startColor;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Clamp01(elapsed / fadeDuration);
                    fadeOverlayImage.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(fadeDuration);
            }

            PlayerHealth.HasCheckpoint = false;

            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, activationDistance);

            Gizmos.color = new Color(1f, 0.4f, 0f);
            Vector3 basePos = transform.position + new Vector3(0f, 0f, vfxZOffset);
            Gizmos.DrawWireSphere(basePos + Vector3.up * explosionVerticalSpacing, 0.4f);
            Gizmos.DrawWireSphere(basePos, 0.4f);
            Gizmos.DrawWireSphere(basePos + Vector3.down * explosionVerticalSpacing, 0.4f);
        }
    }
}
