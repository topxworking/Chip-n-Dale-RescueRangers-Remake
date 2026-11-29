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

        [Header("เสียงเฉพาะตัวละคร (ไม่บังคับ)")]
        [Tooltip("ใส่เสียงเฉพาะของตัวละครนี้ (หากเว้นว่างไว้ จะใช้เสียงเริ่มต้นของ CutsceneManager)")]
        public AudioClip customTypingSound;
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

        [Header("Typing Audio (เสียงตอนข้อความกำลังเล่น)")]
        [Tooltip("AudioSource สำหรับเล่นเสียงข้อความ (หากเว้นว่าง ระบบจะสร้างให้อัตโนมัติ)")]
        [SerializeField] private AudioSource typingAudioSource;
        [Tooltip("ไฟล์เสียงที่เล่นระหว่างข้อความกำลังพิมพ์")]
        [SerializeField] private AudioClip typingSound;
        [Range(0f, 1f)]
        [SerializeField] private float typingVolume = 0.8f;
        [Tooltip("ติ๊กถูก = เล่นเสียงวนต่อเนื่องแล้วหยุดเมื่อพิมพ์จบ | เอาออก = เล่นเสียงสั้นๆ ทีละตัวอักษร")]
        [SerializeField] private bool loopTypingSound = true;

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

        private void Awake()
        {
            if (typingAudioSource == null)
            {
                typingAudioSource = GetComponent<AudioSource>();
                if (typingAudioSource == null)
                {
                    typingAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            typingAudioSource.playOnAwake = false;
        }

        private void Start()
        {
            StartCoroutine(FadeInRoutine());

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
            StopTypingSound();
        }

        private void OnAdvanceDialog()
        {
            if (_isFading) return;

            if (_isTyping)
            {
                if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
                StopTypingSound();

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
            StopTypingSound();

            AudioClip clipToUse = line.customTypingSound != null ? line.customTypingSound : typingSound;
            _typingCoroutine = StartCoroutine(TypeMessageRoutine(line.message, clipToUse));
        }

        private IEnumerator TypeMessageRoutine(string message, AudioClip clip)
        {
            _isTyping = true;
            dialogText.text = "";

            if (loopTypingSound && clip != null && typingAudioSource != null)
            {
                typingAudioSource.clip = clip;
                typingAudioSource.volume = typingVolume;
                typingAudioSource.loop = true;
                typingAudioSource.Play();
            }

            foreach (char letter in message.ToCharArray())
            {
                dialogText.text += letter;

                if (!loopTypingSound && clip != null && typingAudioSource != null && !char.IsWhiteSpace(letter))
                {
                    typingAudioSource.PlayOneShot(clip, typingVolume);
                }

                yield return new WaitForSeconds(typingSpeed);
            }

            StopTypingSound();
            _isTyping = false;
        }

        private void StopTypingSound()
        {
            if (typingAudioSource != null && typingAudioSource.isPlaying)
            {
                typingAudioSource.Stop();
            }
        }

        private void FinishCutscene()
        {
            StopTypingSound();

            if (dialogBoxPanel != null) dialogBoxPanel.SetActive(false);
            if (leftNamePanel != null) leftNamePanel.SetActive(false);
            if (rightNamePanel != null) rightNamePanel.SetActive(false);
            if (leftPortrait != null) leftPortrait.enabled = false;
            if (rightPortrait != null) rightPortrait.enabled = false;

            StartCoroutine(FadeAndLoadRoutine());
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
