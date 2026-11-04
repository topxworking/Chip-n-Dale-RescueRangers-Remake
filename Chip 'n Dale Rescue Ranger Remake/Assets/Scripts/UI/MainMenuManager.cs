using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        private void Start()
        {
            if (fadeOverlay != null)
            {
                Color c = fadeOverlay.color;
                c.a = 0f;
                fadeOverlay.color = c;
                fadeOverlay.gameObject.SetActive(false);
            }

            ShowPanel(titlePanel);
        }

        public void OnPlayClicked()
        {
            ShowPanel(modeSelectPanel);
        }

        public void OnControlsClicked()
        {
            ShowPanel(controlsPanel);
        }

        public void OnQuitClicked()
        {
            Debug.Log("Quit Game");
            Application.Quit();
        }

        public void Select1PlayerMode()
        {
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
            Player1Character = "Dale";
            StartCoroutine(FadeAndLoadRoutine());
        }

        public void OnBackToTitleClicked()
        {
            ShowPanel(titlePanel);
        }

        public void OnBackToModeSelectClicked()
        {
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

            Debug.Log($"[MainMenu] เตรียมโหลด Cutscene... (ผู้เล่น: {NumberOfPlayers} คน, P1: {Player1Character})");
            SceneManager.LoadScene(cutsceneSceneName);
        }
    }
}
