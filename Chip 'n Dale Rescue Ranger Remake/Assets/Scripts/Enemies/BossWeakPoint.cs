using System.Collections;
using UnityEngine;
using RescueRangers.Core;

namespace RescueRangers.Enemies.Bosses
{
    [RequireComponent(typeof(Collider))]
    public class BossWeakPoint : MonoBehaviour, IDamageable
    {
        [SerializeField] private Zone0Boss mainBoss;

        [Header("Damage Visuals (เอฟเฟกต์ตอนโดนตี)")]
        [SerializeField] private Renderer weakPointRenderer;
        [SerializeField] private float blinkInterval = 0.1f;
        [SerializeField] private Material whiteFlashMaterial;

        [Header("Effects")]
        [SerializeField] private GameObject lightningParticlePrefab;
        [SerializeField] private Vector3 effectOffset = new Vector3(0f, 1f, 0f);

        private Material _originalMaterial;
        private Coroutine _flashCoroutine;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;

            if (weakPointRenderer == null)
            {
                weakPointRenderer = GetComponent<Renderer>();
            }

            if (weakPointRenderer != null)
            {
                _originalMaterial = weakPointRenderer.sharedMaterial;
            }
        }

        public void TakeDamage(int amount)
        {
            if (mainBoss != null)
            {
                if (mainBoss.IsInvulnerable || mainBoss.IsDefeated) return;

                mainBoss.TakeDamage(amount);

                if (lightningParticlePrefab != null)
                {
                    Instantiate(lightningParticlePrefab, transform.position + effectOffset, Quaternion.identity);
                }

                if (weakPointRenderer != null && whiteFlashMaterial != null)
                {
                    if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
                    _flashCoroutine = StartCoroutine(FlashWhiteRoutine());
                }
            }
        }

        private IEnumerator FlashWhiteRoutine()
        {
            float totalDuration = mainBoss != null ? mainBoss.InvulnerabilityDuration : 1.5f;
            float elapsed = 0f;
            bool isWhite = true;

            float interval = blinkInterval > 0f ? blinkInterval : 0.1f;

            while (elapsed < totalDuration)
            {
                weakPointRenderer.sharedMaterial = isWhite ? whiteFlashMaterial : _originalMaterial;
                isWhite = !isWhite;

                yield return new WaitForSeconds(interval);
                elapsed += interval;
            }

            weakPointRenderer.sharedMaterial = _originalMaterial;
        }

        private void OnDisable()
        {
            if (weakPointRenderer != null && _originalMaterial != null)
            {
                weakPointRenderer.sharedMaterial = _originalMaterial;
            }
        }
    }
}
