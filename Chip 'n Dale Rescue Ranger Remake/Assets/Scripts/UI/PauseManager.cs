using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class PauseManager : MonoBehaviour
    {
        public static PauseManager Instance { get; private set; }
        public static bool IsPaused { get; private set; }

        [Header("Input System")]
        [SerializeField] private InputActionReference pauseAction;

        [Header("UI References")]
        [Tooltip("ลาก Panel หน้าต่าง Pause Menu มาใส่")]
        [SerializeField] private GameObject pausePanel;

        [Header("Scene Settings")]
        [SerializeField] private string mapSceneName = "MapScreen";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private PlayerHealth _playerHealth;

        private void Awake()
        {
            Instance = this;
            IsPaused = false;
            Time.timeScale = 1f;

            if (pausePanel != null)
                pausePanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.Enable();
                pauseAction.action.performed += OnPausePerformed;
            }
        }

        private void OnDisable()
        {
            if (pauseAction != null && pauseAction.action != null)
            {
                pauseAction.action.performed -= OnPausePerformed;
            }
        }

        private void Start()
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        private void Update()
        {
            if (pauseAction == null || pauseAction.action == null)
            {
                bool keyboardPressed = Keyboard.current != null &&
                    (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame);

                bool gamepadPressed = Gamepad.current != null &&
                    Gamepad.current.startButton.wasPressedThisFrame;

                if (keyboardPressed || gamepadPressed)
                {
                    TogglePause();
                }
            }
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            TogglePause();
        }

        public void TogglePause()
        {
            if (_playerHealth != null && _playerHealth.IsDead) return;

            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }

        public void PauseGame()
        {
            IsPaused = true;
            Time.timeScale = 0f;

            if (pausePanel != null)
                pausePanel.SetActive(true);
        }

        public void ResumeGame()
        {
            IsPaused = false;
            Time.timeScale = 1f;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            if (pausePanel != null)
                pausePanel.SetActive(false);
        }

        public void RestartLevel()
        {
            IsPaused = false;
            Time.timeScale = 1f;

            PlayerHealth.HasCheckpoint = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitToMap()
        {
            IsPaused = false;
            Time.timeScale = 1f;

            PlayerHealth.HasCheckpoint = false;
            SceneManager.LoadScene(mapSceneName);
        }

        public void QuitToMainMenu()
        {
            IsPaused = false;
            Time.timeScale = 1f;

            PlayerHealth.HasCheckpoint = false;
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                IsPaused = false;
                Time.timeScale = 1f;
                Instance = null;
            }
        }
    }
}
