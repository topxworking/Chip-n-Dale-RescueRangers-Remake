using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace RescueRangers.UI
{
    public class MainMenuManager : MonoBehaviour
    {
        [Header("Menu Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject modeSelectPanel;
        [SerializeField] private GameObject charSelectPanel;

        [Header("Next Scene")]
        [SerializeField] private string cutsceneSceneName = "Cutscene_01";

        public static int NumberOfPlayers = 1;
        public static string Player1Character = "Chip";

        private IDisposable _anyButtonPressSubscription;

        private void Start()
        {
            ShowPanel(titlePanel);
        }

        private void OnEnable()
        {
            _anyButtonPressSubscription = InputSystem.onAnyButtonPress.Call(control => OnAnyButtonPressed(control));
        }

        private void OnDisable()
        {
            _anyButtonPressSubscription?.Dispose();
        }

        private void OnAnyButtonPressed(InputControl control)
        {
            if (titlePanel.activeSelf)
            {
                ShowPanel(modeSelectPanel);
            }
        }

        public void Select1PlayerMode()
        {
            NumberOfPlayers = 1;
            ShowPanel(charSelectPanel);
        }

        public void Select2PlayerMode()
        {
            NumberOfPlayers = 2;
            Player1Character = "Chip";
            LoadCutscene();
        }

        public void SelectCharacterChip()
        {
            Player1Character = "Chip";
            LoadCutscene();
        }

        public void SelectCharacterDale()
        {
            Player1Character = "Dale";
            LoadCutscene();
        }

        private void LoadCutscene()
        {
            Debug.Log($"[MainMenu] เตรียมโหลด Cutscene... (ผู้เล่น: {NumberOfPlayers} คน, P1: {Player1Character})");
            SceneManager.LoadScene(cutsceneSceneName);
        }

        private void ShowPanel(GameObject panelToShow)
        {
            titlePanel.SetActive(false);
            modeSelectPanel.SetActive(false);
            charSelectPanel.SetActive(false);

            if (panelToShow != null)
                panelToShow.SetActive(true);
        }
    }
}
