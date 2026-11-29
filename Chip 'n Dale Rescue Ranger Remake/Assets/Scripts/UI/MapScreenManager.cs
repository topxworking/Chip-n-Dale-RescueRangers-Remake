using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace RescueRangers.UI
{
    public class MapScreenManager : MonoBehaviour
    {
        public static int MapProgress = 0;

        [Header("Map Nodes (ลากจาก Hierarchy มาใส่)")]
        [SerializeField] private RectTransform mapPinNode;
        [SerializeField] private RectTransform zone0Point;
        [SerializeField] private RectTransform zoneAPoint;
        [Tooltip("ปรับตำแหน่งหมุดให้เยื้องจากจุด Node (ค่า Y เป็นบวก = เลื่อนขึ้นด้านบน)")]
        [SerializeField] private Vector2 pinOffset = new Vector2(0f, 35f);

        [Header("Animation Settings")]
        [SerializeField] private float pinMoveDuration = 1.5f;
        [SerializeField] private Button zoneA_Button;

        [Header("UI Transitions")]
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private float fadeDuration = 1.0f;

        private bool _isTransitioning = false;

        private void Start()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                StartCoroutine(FadeInRoutine());
            }

            if (MapProgress >= 1)
            {
                StartCoroutine(AnimatePinToZoneA());
            }
            else
            {
                if (mapPinNode != null && zone0Point != null)
                    mapPinNode.position = GetPinPosition(zone0Point);

                if (zoneA_Button != null) zoneA_Button.interactable = false;
            }
        }

        private Vector3 GetPinPosition(RectTransform targetNode)
        {
            if (targetNode == null) return Vector3.zero;
            float scaleFactor = mapPinNode != null ? mapPinNode.lossyScale.y : 1f;
            Vector3 scaledOffset = new Vector3(pinOffset.x, pinOffset.y, 0f) * scaleFactor;
            return targetNode.position + scaledOffset;
        }

        private IEnumerator AnimatePinToZoneA()
        {
            Vector3 startPos = GetPinPosition(zone0Point);
            Vector3 targetPos = GetPinPosition(zoneAPoint);

            mapPinNode.position = startPos;

            if (zoneA_Button != null) zoneA_Button.interactable = false;

            yield return new WaitForSeconds(fadeDuration + 0.5f);

            float elapsed = 0f;

            while (elapsed < pinMoveDuration)
            {
                elapsed += Time.deltaTime;
                mapPinNode.position = Vector3.Lerp(startPos, targetPos, elapsed / pinMoveDuration);
                yield return null;
            }

            mapPinNode.position = targetPos;

            if (zoneA_Button != null) zoneA_Button.interactable = true;
        }

        public void SelectZone(string zoneSceneName)
        {
            if (_isTransitioning) return;
            StartCoroutine(FadeOutAndLoadRoutine(zoneSceneName));
        }

        private IEnumerator FadeInRoutine()
        {
            float elapsed = 0f;
            Color startColor = fadeOverlay.color;
            startColor.a = 1f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                fadeOverlay.color = new Color(startColor.r, startColor.g, startColor.b, 1f - Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }
            fadeOverlay.gameObject.SetActive(false);
        }

        private IEnumerator FadeOutAndLoadRoutine(string sceneName)
        {
            _isTransitioning = true;
            fadeOverlay.gameObject.SetActive(true);

            float elapsed = 0f;
            Color startColor = fadeOverlay.color;
            startColor.a = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                fadeOverlay.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }

            SceneManager.LoadScene(sceneName);
        }
    }
}
