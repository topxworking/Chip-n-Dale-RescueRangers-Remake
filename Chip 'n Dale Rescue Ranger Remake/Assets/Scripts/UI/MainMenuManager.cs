using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class MainMenuManager : MonoBehaviour
    {
        [Header("Menu Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject modeSelectPanel;
        [SerializeField] private GameObject charSelectPanel;
        [SerializeField] private GameObject controlsPanel;

        [Header("Transition & Next Scene")]
        [SerializeField] private string cutsceneSceneName = "Cutscene_01";
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private float fadeDuration = 1.0f;

        public static int NumberOfPlayers = 1;
        public static string Player1Character = "Dale";

        private bool _isTransitioning = false;

        private void Awake()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                Color c = fadeOverlay.color;
                c.a = 1f;
                fadeOverlay.color = c;
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            ResetAllGameData();

            ShowPanel(titlePanel);

            if (fadeOverlay != null)
            {
                StartCoroutine(FadeInOnStartRoutine());
            }
        }

        public static void ResetAllGameData()
        {
            PlayerHealth.GlobalHealth = -1;
            PlayerHealth.GlobalLives = -1;

            PlayerHealth.GlobalStars = 0;
            PlayerHealth.GlobalFlowers = 0;

            PlayerHealth.HasCheckpoint = false;
            PlayerHealth.CheckpointPosition = Vector3.zero;

            MapScreenManager.MapProgress = 0;

            NumberOfPlayers = 1;
            Player1Character = "Dale";
        }

        private IEnumerator FadeInOnStartRoutine()
        {
            yield return StartCoroutine(FadeRoutine(1f, 0f));
            fadeOverlay.gameObject.SetActive(false);
        }

        public void OnPlayClicked()
        {
            if (_isTransitioning) return;
            ResetAllGameData();
            ShowPanel(modeSelectPanel);
        }

        public void OnControlsClicked()
        {
            if (_isTransitioning) return;
            ShowPanel(controlsPanel);
        }

        public void OnQuitClicked()
        {
            if (_isTransitioning) return;
            Debug.Log("Quit Game");
            Application.Quit();
        }

        public void Select1PlayerMode()
        {
            if (_isTransitioning) return;
            NumberOfPlayers = 1;
            ShowPanel(charSelectPanel);
        }

        public void Select2PlayerMode()
        {
            Debug.Log("2 Player Mode is disabled.");
        }

        public void SelectCharacterChip()
        {
            Debug.Log("Chip is not available.");
        }

        public void SelectCharacterDale()
        {
            if (_isTransitioning) return;
            Player1Character = "Dale";
            StartCoroutine(FadeAndLoadRoutine());
        }

        public void OnBackToTitleClicked()
        {
            if (_isTransitioning) return;
            ShowPanel(titlePanel);
        }

        public void OnBackToModeSelectClicked()
        {
            if (_isTransitioning) return;
            ShowPanel(modeSelectPanel);
        }

        private void ShowPanel(GameObject panelToShow)
        {
            if (titlePanel != null) titlePanel.SetActive(false);
            if (modeSelectPanel != null) modeSelectPanel.SetActive(false);
            if (charSelectPanel != null) charSelectPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);

            if (panelToShow != null)
                panelToShow.SetActive(true);
        }

        private IEnumerator FadeAndLoadRoutine()
        {
            _isTransitioning = true;

            if (fadeOverlay != null)
            {
                yield return StartCoroutine(FadeRoutine(0f, 1f));
            }

            Debug.Log($"[MainMenu] เตรียมโหลด Cutscene... (ผู้เล่น: {NumberOfPlayers} คน, P1: {Player1Character})");
            SceneManager.LoadScene(cutsceneSceneName);
        }

        private IEnumerator FadeRoutine(float startAlpha, float endAlpha)
        {
            if (fadeOverlay == null) yield break;

            fadeOverlay.gameObject.SetActive(true);
            Color baseColor = fadeOverlay.color;
            baseColor.a = startAlpha;
            fadeOverlay.color = baseColor;

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(elapsed / fadeDuration));
                fadeOverlay.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                yield return null;
            }

            fadeOverlay.color = new Color(baseColor.r, baseColor.g, baseColor.b, endAlpha);
        }
    }
}
