using System.Collections;
using UnityEngine;
using RescueRangers.Core;

namespace RescueRangers.Enemies.Bosses
{
    [RequireComponent(typeof(Collider))]
    public class BossWeakPoint : MonoBehaviour, IDamageable
    {
        [Tooltip("ลาก Game Object ที่มีสคริปต์ Zone0Boss มาใส่ช่องนี้")]
        [SerializeField] private Zone0Boss mainBoss;

        [Header("Damage Visuals (เอฟเฟกต์ตอนโดนตี)")]
        [Tooltip("Renderer ของจุดอ่อนที่ต้องการให้กระพริบ")]
        [SerializeField] private Renderer weakPointRenderer;
        [Tooltip("ความถี่ในการสลับสีขาวกับสีเดิม (วินาที)")]
        [SerializeField] private float blinkInterval = 0.1f;
        [Tooltip("Material สีขาวสำหรับตอนกระพริบ")]
        [SerializeField] private Material whiteFlashMaterial;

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
