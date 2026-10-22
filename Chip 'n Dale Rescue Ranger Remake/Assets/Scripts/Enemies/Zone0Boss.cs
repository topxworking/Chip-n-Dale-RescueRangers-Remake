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

        [Header("Activation (ระบบตื่น)")]
        [Tooltip("ระยะห่างที่จะทำให้บอสเริ่มโจมตี")]
        [SerializeField] private float activationDistance = 12f;

        [Header("I-Frames & Visuals (อมตะ & กระพริบ)")]
        [SerializeField] private float invulnerabilityDuration = 1.5f;
        [SerializeField] private Renderer[] bossRenderers;

        [Header("Lightning Attack (แยกจุดยิงซ้าย/ขวาชัดเจน)")]
        [SerializeField] private LightningProjectile lightningPrefab;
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

            yield return new WaitForSeconds(0.2f);

            if (leftShootPoints != null && leftShootPoints.Length > 0)
            {
                Transform leftPoint = leftShootPoints[Random.Range(0, leftShootPoints.Length)];
                Vector3 dirToPlayerLeft = _playerTarget.position - leftPoint.position;
                LightningProjectile leftLightning = Instantiate(lightningPrefab, leftPoint.position, Quaternion.identity);
                leftLightning.Fire(dirToPlayerLeft);
            }

            if (rightShootPoints != null && rightShootPoints.Length > 0)
            {
                Transform rightPoint = rightShootPoints[Random.Range(0, rightShootPoints.Length)];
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
            SetHandState(true, true);
            if (explosionPrefab != null) Instantiate(explosionPrefab, transform.position, Quaternion.identity);

            foreach (var r in bossRenderers)
            {
                if (r != null) r.enabled = false;
            }

            StartCoroutine(DefeatSequenceRoutine());
        }

        private IEnumerator DefeatSequenceRoutine()
        {
            yield return new WaitForSeconds(delayBeforeFade);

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

            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, activationDistance);
        }
    }
}
