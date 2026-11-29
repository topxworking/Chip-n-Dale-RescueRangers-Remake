using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

namespace RescueRangers.UI
{
    [Serializable]
    public class CharacterOption
    {
        public string characterName = "Chip";
        public Sprite characterPortrait;
        [TextArea(2, 3)]
        public string description;
    }

    public class CharacterSelectManager : MonoBehaviour
    {
        public static int SelectedCharacterIndex { get; private set; } = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticData()
        {
            SelectedCharacterIndex = 0;
        }

        [Header("Character List (รายชื่อตัวละคร)")]
        [SerializeField] private CharacterOption[] characters;

        [Header("UI References")]
        [SerializeField] private GameObject characterSelectPanel;
        [SerializeField] private Image characterPortraitImage;
        [SerializeField] private TextMeshProUGUI characterNameText;
        [SerializeField] private TextMeshProUGUI characterDescriptionText;
        [SerializeField] private Button leftArrowButton;
        [SerializeField] private Button rightArrowButton;
        [SerializeField] private Button confirmButton;

        [Header("UI Fade Transition")]
        [Tooltip("ลาก Image สีดำเต็มจอสำหรับใช้เฟดเปลี่ยนฉากมาใส่")]
        [SerializeField] private Image blackFadeImage;
        [SerializeField] private float fadeDuration = 1f;

        [Header("Scene Transition")]
        [Tooltip("ชื่อ Scene ถัดไปเมื่อกดยืนยันเลือกตัวละคร (เช่น MapScreen หรือ Zone0)")]
        [SerializeField] private string nextSceneName = "MapScreen";

        private int _currentIndex = 0;
        private bool _isTransitioning = false;

        private void Awake()
        {
            if (leftArrowButton != null)
                leftArrowButton.onClick.AddListener(SelectPrevious);

            if (rightArrowButton != null)
                rightArrowButton.onClick.AddListener(SelectNext);

            if (confirmButton != null)
                confirmButton.onClick.AddListener(ConfirmSelection);

            if (blackFadeImage != null)
            {
                Color c = blackFadeImage.color;
                c.a = 0f;
                blackFadeImage.color = c;
                blackFadeImage.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            _isTransitioning = false;
            _currentIndex = Mathf.Clamp(SelectedCharacterIndex, 0, Mathf.Max(0, characters.Length - 1));
            UpdateCharacterDisplay();
        }

        private void Update()
        {
            if (_isTransitioning) return;
            if (characterSelectPanel != null && !characterSelectPanel.activeInHierarchy) return;
            if (characters == null || characters.Length == 0) return;

            bool moveLeft = false;
            bool moveRight = false;
            bool confirm = false;

            if (Keyboard.current != null)
            {
                moveLeft = Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame;
                moveRight = Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame;
                confirm = Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame;
            }

            if (Gamepad.current != null)
            {
                moveLeft |= Gamepad.current.dpad.left.wasPressedThisFrame;
                moveRight |= Gamepad.current.dpad.right.wasPressedThisFrame;
                confirm |= Gamepad.current.buttonSouth.wasPressedThisFrame;
            }

            if (moveLeft) SelectPrevious();
            else if (moveRight) SelectNext();
            else if (confirm) ConfirmSelection();
        }

        public void OpenPanel()
        {
            if (_isTransitioning) return;

            if (characterSelectPanel != null)
            {
                characterSelectPanel.SetActive(true);
                UpdateCharacterDisplay();
            }
        }

        public void ClosePanel()
        {
            if (_isTransitioning) return;

            if (characterSelectPanel != null)
                characterSelectPanel.SetActive(false);
        }

        public void SelectPrevious()
        {
            if (_isTransitioning || characters == null || characters.Length == 0) return;

            _currentIndex--;
            if (_currentIndex < 0)
                _currentIndex = characters.Length - 1;

            PlaySwitchSFX();
            UpdateCharacterDisplay();
        }

        public void SelectNext()
        {
            if (_isTransitioning || characters == null || characters.Length == 0) return;

            _currentIndex++;
            if (_currentIndex >= characters.Length)
                _currentIndex = 0;

            PlaySwitchSFX();
            UpdateCharacterDisplay();
        }

        private void UpdateCharacterDisplay()
        {
            if (characters == null || characters.Length == 0) return;

            CharacterOption current = characters[_currentIndex];

            if (characterPortraitImage != null)
            {
                characterPortraitImage.sprite = current.characterPortrait;
                characterPortraitImage.preserveAspect = true;
            }

            if (characterNameText != null)
                characterNameText.text = current.characterName;

            if (characterDescriptionText != null)
                characterDescriptionText.text = current.description;
        }

        public void ConfirmSelection()
        {
            if (_isTransitioning) return;

            SelectedCharacterIndex = _currentIndex;
            StartCoroutine(ConfirmAndFadeRoutine());
        }

        private IEnumerator ConfirmAndFadeRoutine()
        {
            _isTransitioning = true;

            if (RescueRangers.Audio.AudioManager.Instance != null)
                RescueRangers.Audio.AudioManager.Instance.PlayPickupItem();

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                float elapsed = 0f;
                Color startColor = blackFadeImage.color;
                startColor.a = 0f;
                blackFadeImage.color = startColor;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Clamp01(elapsed / fadeDuration);
                    blackFadeImage.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }

                blackFadeImage.color = new Color(startColor.r, startColor.g, startColor.b, 1f);
            }
            else
            {
                yield return new WaitForSeconds(fadeDuration);
            }

            if (!string.IsNullOrEmpty(nextSceneName))
                SceneManager.LoadScene(nextSceneName);
        }

        private void PlaySwitchSFX()
        {
            if (RescueRangers.Audio.AudioManager.Instance != null)
                RescueRangers.Audio.AudioManager.Instance.PlayCollect();
        }
    }
}
