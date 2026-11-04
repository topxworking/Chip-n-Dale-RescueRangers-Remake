using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace RescueRangers.UI
{
    [Serializable]
    public class DialogLine
    {
        [Header("ข้อมูลการพูด")]
        public string speakerName;
        [TextArea(3, 5)] public string message;

        [Header("รูปตัวละคร")]
        public Sprite leftCharacterSprite;
        public Sprite rightCharacterSprite;

        [Tooltip("ใครเป็นคนพูด? (ติ๊กถูก = ฝั่งซ้ายพูด/ป้ายชื่ออยู่ซ้าย, ไม่ติ๊ก = ฝั่งขวาพูด/ป้ายชื่ออยู่ขวา)")]
        public bool isSpeakingLeft = true;
    }

    public class CutsceneManager : MonoBehaviour
    {
        [Header("UI References - Dialog Box")]
        [SerializeField] private GameObject dialogBoxPanel;
        [SerializeField] private TextMeshProUGUI dialogText;

        [Header("UI References - Name Panels (ป้ายชื่อ)")]
        [SerializeField] private GameObject leftNamePanel;
        [SerializeField] private TextMeshProUGUI leftNameText;
        [SerializeField] private GameObject rightNamePanel;
        [SerializeField] private TextMeshProUGUI rightNameText;

        [Header("UI References - Portraits (รูปภาพ)")]
        [SerializeField] private Image leftPortrait;
        [SerializeField] private Image rightPortrait;

        [Header("Settings")]
        [SerializeField] private float typingSpeed = 0.05f;
        [SerializeField] private Color activeColor = Color.white;
        [SerializeField] private Color inactiveColor = Color.gray;

        [Header("Dialogues")]
        [SerializeField] private List<DialogLine> dialogLines = new List<DialogLine>();

        [Header("Transition & Next Scene")]
        [SerializeField] private string nextSceneName = "Zone0_1";
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private float fadeDuration = 1.0f;

        private int _currentLineIndex = 0;
        private bool _isTyping = false;
        private bool _isFading = false;
        private Coroutine _typingCoroutine;
        private IDisposable _anyButtonPressSubscription;

        private void Start()
        {
            if (fadeOverlay != null)
            {
                Color c = fadeOverlay.color;
                c.a = 0f;
                fadeOverlay.color = c;
                fadeOverlay.gameObject.SetActive(false);
            }

            if (dialogLines.Count > 0)
            {
                ShowDialogLine(_currentLineIndex);
            }
            else
            {
                FinishCutscene();
            }
        }

        private void OnEnable()
        {
            _anyButtonPressSubscription = InputSystem.onAnyButtonPress.Call(control => OnAdvanceDialog());
        }

        private void OnDisable()
        {
            _anyButtonPressSubscription?.Dispose();
        }

        private void OnAdvanceDialog()
        {
            if (_isFading) return;

            if (fadeOverlay != null)
            {
                Color c = fadeOverlay.color;
                c.a = 0f;
                fadeOverlay.color = c;
                fadeOverlay.gameObject.SetActive(false);
            }

            if (_isTyping)
            {
                if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
                dialogText.text = dialogLines[_currentLineIndex].message;
                _isTyping = false;
            }
            else
            {
                _currentLineIndex++;
                if (_currentLineIndex < dialogLines.Count)
                {
                    ShowDialogLine(_currentLineIndex);
                }
                else
                {
                    FinishCutscene();
                }
            }
        }

        private void ShowDialogLine(int index)
        {
            DialogLine line = dialogLines[index];

            if (line.isSpeakingLeft)
            {
                if (leftNamePanel != null) leftNamePanel.SetActive(true);
                if (leftNameText != null) leftNameText.text = line.speakerName;

                if (rightNamePanel != null) rightNamePanel.SetActive(false);
            }
            else
            {
                if (rightNamePanel != null) rightNamePanel.SetActive(true);
                if (rightNameText != null) rightNameText.text = line.speakerName;

                if (leftNamePanel != null) leftNamePanel.SetActive(false);
            }

            if (leftPortrait != null)
            {
                if (line.leftCharacterSprite != null)
                {
                    leftPortrait.sprite = line.leftCharacterSprite;
                    leftPortrait.gameObject.SetActive(true);
                }
                else
                {
                    leftPortrait.gameObject.SetActive(false);
                }
                leftPortrait.color = line.isSpeakingLeft ? activeColor : inactiveColor;
            }

            if (rightPortrait != null)
            {
                if (line.rightCharacterSprite != null)
                {
                    rightPortrait.sprite = line.rightCharacterSprite;
                    rightPortrait.gameObject.SetActive(true);
                }
                else
                {
                    rightPortrait.gameObject.SetActive(false);
                }
                rightPortrait.color = !line.isSpeakingLeft ? activeColor : inactiveColor;
            }

            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            _typingCoroutine = StartCoroutine(TypeMessageRoutine(line.message));
        }

        private IEnumerator TypeMessageRoutine(string message)
        {
            _isTyping = true;
            dialogText.text = "";

            foreach (char letter in message.ToCharArray())
            {
                dialogText.text += letter;
                yield return new WaitForSeconds(typingSpeed);
            }

            _isTyping = false;
        }

        private void FinishCutscene()
        {

            if (dialogBoxPanel != null) dialogBoxPanel.SetActive(false);
            if (leftNamePanel != null) leftNamePanel.SetActive(false);
            if (rightNamePanel != null) rightNamePanel.SetActive(false);
            if (leftPortrait != null) leftPortrait.enabled = false;
            if (rightPortrait != null) rightPortrait.enabled = false;

            StartCoroutine(FadeAndLoadRoutine());
        }

        private IEnumerator FadeAndLoadRoutine()
        {
            _isFading = true;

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
                    float a = Mathf.Clamp01(elapsed / fadeDuration);
                    fadeOverlay.color = new Color(startColor.r, startColor.g, startColor.b, a);
                    yield return null;
                }
            }

            SceneManager.LoadScene(nextSceneName);
        }
    }
}
