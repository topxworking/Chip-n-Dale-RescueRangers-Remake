using System.Collections;
using UnityEngine;
using RescueRangers.Core;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class TestDummyEnemy : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private bool resetAfterDeath = true;
        [SerializeField] private float resetDelay = 2f;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color hitFlashColor = Color.red;
        [SerializeField] private float hitFlashDuration = 0.15f;
        [SerializeField] private string colorPropertyName = "_Color";

        [Header("Optional Simple Patrol")]
        [SerializeField] private bool patrol = false;
        [SerializeField] private float patrolDistance = 3f;
        [SerializeField] private float patrolSpeed = 1.5f;

        private int _currentHealth;
        private Color _originalColor;
        private Vector3 _startPos;
        private MaterialPropertyBlock _mpb;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _startPos = transform.position;

            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();

            if (targetRenderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                _originalColor = targetRenderer.sharedMaterial.color;
            }
        }

        private void Update()
        {
            if (!patrol) return;

            float x = _startPos.x + Mathf.PingPong(Time.time * patrolSpeed, patrolDistance * 2f) - patrolDistance;
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
        }

        public void TakeDamage(int amount)
        {
            if (_currentHealth <= 0) return;

            _currentHealth -= amount;
            Debug.Log($"[TEST] '{name}' โดนดาเมจ {amount} -> เหลือเลือด {Mathf.Max(_currentHealth, 0)}/{maxHealth}", this);

            if (targetRenderer != null)
            {
                if (_flashRoutine != null) StopCoroutine(_flashRoutine);
                _flashRoutine = StartCoroutine(FlashHit());
            }

            if (_currentHealth <= 0) Die();
        }

        private IEnumerator FlashHit()
        {
            _mpb.SetColor(colorPropertyName, hitFlashColor);
            targetRenderer.SetPropertyBlock(_mpb);

            yield return new WaitForSeconds(hitFlashDuration);

            _mpb.SetColor(colorPropertyName, _originalColor);
            targetRenderer.SetPropertyBlock(_mpb);
        }

        private void Die()
        {
            Debug.Log($"[TEST] '{name}' ตายแล้ว!", this);

            if (resetAfterDeath)
            {
                gameObject.SetActive(false);
                Invoke(nameof(ResetDummy), resetDelay);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void ResetDummy()
        {
            _currentHealth = maxHealth;
            transform.position = _startPos;
            gameObject.SetActive(true);
            Debug.Log($"[TEST] '{name}' รีเซ็ตศัตรูแล้ว", this);
        }
    }
}
