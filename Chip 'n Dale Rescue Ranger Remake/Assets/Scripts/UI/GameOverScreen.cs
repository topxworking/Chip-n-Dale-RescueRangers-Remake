using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class GameOverScreen : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Text คำว่า Game Over ที่จะ Fade ขึ้นมาและโชว์ค้างไว้")]
        [SerializeField] private GameObject gameOverTextObject;
        [Tooltip("กล่อง UI ที่มีปุ่ม Continue และ Quit")]
        [SerializeField] private GameObject buttonMenuObject;
        [Tooltip("ปุ่ม Continue (สำหรับบังคับให้เลือกอัตโนมัติเมื่อใช้จอย/คีย์บอร์ด)")]
        [SerializeField] private Button continueButton;

        [Header("Black Fade Transition")]
        [Tooltip("ลาก Image สีดำเต็มจอสำหรับใช้เฟดเข้า-ออกฉากมาใส่")]
        [SerializeField] private Image blackFadeImage;
        [Tooltip("ระยะเวลาในการเฟดจอดำตอนเริ่มและตอนเปลี่ยนฉาก (วินาที)")]
        [SerializeField] private float blackFadeDuration = 0.8f;

        [Header("Animation Settings (ตั้งค่าความนุ่มนวล)")]
        [Tooltip("เวลาที่คำว่า Game Over ค่อยๆ Fade ขึ้นมา (วินาที)")]
        [SerializeField] private float textFadeDuration = 1.0f;
        [Tooltip("ระยะขยายตัวเล็กน้อยของคำว่า Game Over ตอนเปิดฉาก (1 = ไม่ขยาย)")]
        [SerializeField] private float textStartScale = 0.88f;

        [Tooltip("เวลารอหลังจากคำว่า Game Over ขึ้น ก่อนที่ปุ่มจะเริ่ม Fade ลงมา (วินาที)")]
        [SerializeField] private float delayBeforeMenu = 1.2f;
        [Tooltip("เวลาที่กลุ่มปุ่มค่อยๆ Fade และเลื่อนลงมา (วินาที)")]
        [SerializeField] private float menuFadeDuration = 0.7f;
        [Tooltip("ระยะที่กลุ่มปุ่มเลื่อนลงมาจากด้านบน (หน่วย Pixel)")]
        [SerializeField] private float menuSlideDownDistance = 35f;

        [Header("Scene Settings")]
        [Tooltip("ชื่อฉากที่ต้องการให้โหลดเมื่อกด Continue")]
        [SerializeField] private string playSceneName = "Level1";
        [Tooltip("ชื่อฉากที่ต้องการให้โหลดเมื่อกด Quit (เช่น MainMenu)")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private CanvasGroup _textCanvasGroup;
        private CanvasGroup _menuCanvasGroup;
        private RectTransform _textRect;
        private RectTransform _menuRect;

        private Vector3 _textOriginalScale = Vector3.one;
        private Vector2 _menuOriginalAnchoredPos;
        private bool _isMenuReady = false;
        private bool _isTransitioning = false;

        private void Awake()
        {
            if (gameOverTextObject != null)
            {
                _textCanvasGroup = GetOrAddCanvasGroup(gameOverTextObject);
                _textRect = gameOverTextObject.GetComponent<RectTransform>();
                if (_textRect != null) _textOriginalScale = _textRect.localScale;
            }

            if (buttonMenuObject != null)
            {
                _menuCanvasGroup = GetOrAddCanvasGroup(buttonMenuObject);
                _menuRect = buttonMenuObject.GetComponent<RectTransform>();
                if (_menuRect != null) _menuOriginalAnchoredPos = _menuRect.anchoredPosition;
            }

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                Color c = blackFadeImage.color;
                c.a = 1f;
                blackFadeImage.color = c;
            }
        }

        private void Start()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            StartCoroutine(ShowGameOverSequence());
        }

        private void Update()
        {
            if (!_isMenuReady || _isTransitioning || continueButton == null || EventSystem.current == null) return;

            if (EventSystem.current.currentSelectedGameObject == null)
            {
                bool keyboardNav = Keyboard.current != null && (
                    Keyboard.current.upArrowKey.wasPressedThisFrame ||
                    Keyboard.current.downArrowKey.wasPressedThisFrame ||
                    Keyboard.current.leftArrowKey.wasPressedThisFrame ||
                    Keyboard.current.rightArrowKey.wasPressedThisFrame ||
                    Keyboard.current.wKey.wasPressedThisFrame ||
                    Keyboard.current.sKey.wasPressedThisFrame ||
                    Keyboard.current.aKey.wasPressedThisFrame ||
                    Keyboard.current.dKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame
                );

                bool gamepadNav = Gamepad.current != null && (
                    Gamepad.current.dpad.up.wasPressedThisFrame ||
                    Gamepad.current.dpad.down.wasPressedThisFrame ||
                    Gamepad.current.dpad.left.wasPressedThisFrame ||
                    Gamepad.current.dpad.right.wasPressedThisFrame ||
                    Gamepad.current.buttonSouth.wasPressedThisFrame
                );

                if (keyboardNav || gamepadNav)
                {
                    continueButton.Select();
                }
            }
        }

        private CanvasGroup GetOrAddCanvasGroup(GameObject target)
        {
            if (!target.TryGetComponent(out CanvasGroup cg))
            {
                cg = target.AddComponent<CanvasGroup>();
            }
            return cg;
        }

        private IEnumerator ShowGameOverSequence()
        {
            if (gameOverTextObject != null)
            {
                gameOverTextObject.SetActive(true);
                _textCanvasGroup.alpha = 0f;
                if (_textRect != null)
                    _textRect.localScale = _textOriginalScale * textStartScale;
            }

            if (buttonMenuObject != null)
            {
                buttonMenuObject.SetActive(true);
                _menuCanvasGroup.alpha = 0f;
                _menuCanvasGroup.interactable = false;
                _menuCanvasGroup.blocksRaycasts = false;

                if (_menuRect != null)
                    _menuRect.anchoredPosition = _menuOriginalAnchoredPos + Vector2.up * menuSlideDownDistance;
            }

            if (blackFadeImage != null)
            {
                yield return StartCoroutine(FadeBlackRoutine(1f, 0f));
                blackFadeImage.gameObject.SetActive(false);
            }

            if (gameOverTextObject != null)
            {
                float elapsed = 0f;
                while (elapsed < textFadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / textFadeDuration);
                    float smoothT = EaseOutCubic(t);

                    _textCanvasGroup.alpha = smoothT;
                    if (_textRect != null)
                    {
                        _textRect.localScale = Vector3.Lerp(_textOriginalScale * textStartScale, _textOriginalScale, smoothT);
                    }

                    yield return null;
                }

                _textCanvasGroup.alpha = 1f;
                if (_textRect != null) _textRect.localScale = _textOriginalScale;
            }

            if (delayBeforeMenu > 0f)
            {
                yield return new WaitForSecondsRealtime(delayBeforeMenu);
            }

            if (buttonMenuObject != null)
            {
                Vector2 startPos = _menuOriginalAnchoredPos + Vector2.up * menuSlideDownDistance;
                float elapsed = 0f;

                while (elapsed < menuFadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / menuFadeDuration);
                    float smoothT = EaseOutCubic(t);

                    _menuCanvasGroup.alpha = smoothT;
                    if (_menuRect != null)
                    {
                        _menuRect.anchoredPosition = Vector2.Lerp(startPos, _menuOriginalAnchoredPos, smoothT);
                    }

                    yield return null;
                }

                _menuCanvasGroup.alpha = 1f;
                _menuCanvasGroup.interactable = true;
                _menuCanvasGroup.blocksRaycasts = true;
                if (_menuRect != null) _menuRect.anchoredPosition = _menuOriginalAnchoredPos;
            }

            yield return null;

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            _isMenuReady = true;
        }

        private IEnumerator FadeBlackRoutine(float startAlpha, float endAlpha)
        {
            if (blackFadeImage == null) yield break;

            blackFadeImage.gameObject.SetActive(true);
            Color color = blackFadeImage.color;
            color.a = startAlpha;
            blackFadeImage.color = color;

            float elapsed = 0f;
            while (elapsed < blackFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(elapsed / blackFadeDuration));
                blackFadeImage.color = color;
                yield return null;
            }

            color.a = endAlpha;
            blackFadeImage.color = color;
        }

        private float EaseOutCubic(float t)
        {
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        public void OnContinuePressed()
        {
            if (_isTransitioning) return;

            PlayerHealth.GlobalLives = 3;
            PlayerHealth.GlobalStars = 0;
            PlayerHealth.GlobalFlowers = 0;
            PlayerHealth.HasCheckpoint = false;

            StartCoroutine(FadeOutAndExitRoutine(playSceneName, false));
        }

        public void OnQuitPressed()
        {
            if (_isTransitioning) return;

            bool shouldQuitApp = string.IsNullOrEmpty(mainMenuSceneName);
            StartCoroutine(FadeOutAndExitRoutine(mainMenuSceneName, shouldQuitApp));
        }

        private IEnumerator FadeOutAndExitRoutine(string targetScene, bool quitApplication)
        {
            _isTransitioning = true;
            Time.timeScale = 1f;

            if (_menuCanvasGroup != null)
            {
                _menuCanvasGroup.interactable = false;
                _menuCanvasGroup.blocksRaycasts = false;
            }

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayPickupItem();
            }

            if (blackFadeImage != null)
            {
                yield return StartCoroutine(FadeBlackRoutine(0f, 1f));
            }
            else
            {
                yield return new WaitForSecondsRealtime(blackFadeDuration);
            }

            if (quitApplication)
            {
                Application.Quit();
                Debug.Log("Quit Game!");
            }
            else
            {
                SceneManager.LoadScene(targetScene);
            }
        }
    }
}
