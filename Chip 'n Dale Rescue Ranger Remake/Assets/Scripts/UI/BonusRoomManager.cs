using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class BonusRoomManager : MonoBehaviour
    {
        [Header("Zone Info (ตั้งค่าชื่อด่านและความคืบหน้า)")]
        [Tooltip("ชื่อด่านที่จะแสดง เช่น Zone 0 หรือ Zone A")]
        [SerializeField] private string zoneName = "Zone A";
        [Tooltip("ค่า MapProgress ที่จะปลดล็อกเมื่อจบห้องโบนัสนี้ (เช่น จบ Zone 0 = 1, จบ Zone A = 2)")]
        [SerializeField] private int nextMapProgress = 2;

        [Header("Start Sequence UI")]
        [Tooltip("Text สำหรับแสดงคำว่า Zone Clear! (แสดงค้างไว้)")]
        [SerializeField] private TextMeshProUGUI zoneClearText;

        [Tooltip("Text สำหรับแสดงคำว่า Ready แล้วเปลี่ยนเป็น Go!")]
        [SerializeField] private TextMeshProUGUI readyGoText;

        [Header("Bonus Settings")]
        [SerializeField] private float timeLimit = 15f;
        [SerializeField] private float timerSpeedMultiplier = 1.5f;

        [Header("UI References")]
        [SerializeField] private Image fadeOverlay;

        [Header("Next Scene")]
        [SerializeField] private string mapSceneName = "MapScreen";
        [SerializeField] private float fadeDuration = 1.0f;

        private bool _isRoundOver = false;
        private bool _hasStarted = false;

        private PlayerController _playerController;

        private void Start()
        {
            _playerController = FindFirstObjectByType<PlayerController>();

            StartCoroutine(FadeInRoutine());

            if (zoneClearText != null) zoneClearText.gameObject.SetActive(false);
            if (readyGoText != null) readyGoText.gameObject.SetActive(false);

            StartCoroutine(StartSequenceRoutine());
        }

        private IEnumerator StartSequenceRoutine()
        {
            if (_playerController != null)
            {
                _playerController.CanMove = false;
            }

            if (zoneClearText != null)
            {
                zoneClearText.gameObject.SetActive(true);
                zoneClearText.text = $"{zoneName}\nClear!";
            }

            yield return new WaitForSeconds(2.0f);

            if (readyGoText != null)
            {
                readyGoText.gameObject.SetActive(true);
                readyGoText.text = "Ready";
            }

            yield return new WaitForSeconds(1.0f);

            if (readyGoText != null)
            {
                readyGoText.text = "Go!";
            }

            yield return new WaitForSeconds(0.5f);

            if (_playerController != null)
            {
                _playerController.CanMove = true;
            }

            _hasStarted = true;
        }

        private void Update()
        {
            if (_isRoundOver || !_hasStarted) return;

            timeLimit -= Time.deltaTime * timerSpeedMultiplier;

            if (timeLimit <= 0)
            {
                _isRoundOver = true;
                StartCoroutine(EndBonusRoundRoutine());
            }
        }

        private IEnumerator FadeInRoutine()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                float elapsed = 0f;
                Color startColor = fadeOverlay.color;
                startColor.a = 1f;
                fadeOverlay.color = startColor;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float a = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                    fadeOverlay.color = new Color(startColor.r, startColor.g, startColor.b, a);
                    yield return null;
                }

                fadeOverlay.gameObject.SetActive(false);
            }
        }

        private IEnumerator EndBonusRoundRoutine()
        {
            if (_playerController != null)
            {
                _playerController.CanMove = false;
            }

            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                float elapsed = 0f;
                Color startColor = fadeOverlay.color;
                startColor.a = 0f;
                fadeOverlay.color = startColor;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    fadeOverlay.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Clamp01(elapsed / fadeDuration));
                    yield return null;
                }
            }

            PlayerHealth.HasCheckpoint = false;

            MapScreenManager.MapProgress = Mathf.Max(MapScreenManager.MapProgress, nextMapProgress);

            SceneManager.LoadScene(mapSceneName);
        }
    }
}
