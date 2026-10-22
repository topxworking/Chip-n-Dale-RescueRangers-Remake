using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RescueRangers.Level
{
    [RequireComponent(typeof(Collider))]
    public class LevelTransition : MonoBehaviour
    {
        [Header("Transition Settings")]
        [Tooltip("ชื่อฉากห้องบอสที่ต้องการโหลดไป")]
        [SerializeField] private string nextSceneName = "Boss_Zone0";
        [Tooltip("ความเร็วในการเฟดจอ (วินาที)")]
        [SerializeField] private float fadeDuration = 1f;

        [Header("UI Reference")]
        [Tooltip("ลากภาพจอดำจาก Canvas มาใส่ตรงนี้")]
        [SerializeField] private Image blackFadeImage;

        private bool _isTransitioning = false;

        private void Start()
        {
            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                StartCoroutine(FadeRoutine(1f, 0f));
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTransitioning) return;

            if (other.CompareTag("Player"))
            {
                _isTransitioning = true;
                StartCoroutine(TransitionToNextScene());
            }
        }

        private IEnumerator TransitionToNextScene()
        {
            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                yield return StartCoroutine(FadeRoutine(0f, 1f));
            }
            else
            {
                yield return new WaitForSeconds(fadeDuration);
            }

            RescueRangers.Player.PlayerHealth.HasCheckpoint = false;

            SceneManager.LoadScene(nextSceneName);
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

            if (endAlpha <= 0f)
            {
                blackFadeImage.gameObject.SetActive(false);
            }
        }
    }
}
