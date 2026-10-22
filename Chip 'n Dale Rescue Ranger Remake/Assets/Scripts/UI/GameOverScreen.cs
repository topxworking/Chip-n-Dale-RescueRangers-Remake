using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class GameOverScreen : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Text คำว่า Game Over ที่จะโชว์ตอนแรก")]
        [SerializeField] private GameObject gameOverTextObject;
        [Tooltip("กล่อง UI ที่มีปุ่ม Continue และ Quit")]
        [SerializeField] private GameObject buttonMenuObject;

        [Tooltip("ปุ่ม Continue (สำหรับบังคับให้เลือกอัตโนมัติเมื่อใช้จอย/คีย์บอร์ด)")]
        [SerializeField] private Button continueButton;

        [Header("Settings")]
        [Tooltip("เวลารอก่อนที่เมนูจะโผล่ขึ้นมา (วินาที)")]
        [SerializeField] private float delayBeforeMenu = 2.5f;

        [Tooltip("ชื่อฉากที่ต้องการให้โหลดเมื่อกด Continue")]
        [SerializeField] private string playSceneName = "Level1";
        [Tooltip("ชื่อฉากที่ต้องการให้โหลดเมื่อกด Quit (เช่น MainMenu)")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private void Start()
        {
            StartCoroutine(ShowGameOverSequence());
        }

        private IEnumerator ShowGameOverSequence()
        {
            if (gameOverTextObject != null) gameOverTextObject.SetActive(true);
            if (buttonMenuObject != null) buttonMenuObject.SetActive(false);

            yield return new WaitForSeconds(delayBeforeMenu);

            if (gameOverTextObject != null) gameOverTextObject.SetActive(false);
            if (buttonMenuObject != null) buttonMenuObject.SetActive(true);

            if (continueButton != null) continueButton.Select();
        }

        public void OnContinuePressed()
        {
            PlayerHealth.GlobalLives = 3;
            PlayerHealth.GlobalStars = 0;
            PlayerHealth.GlobalFlowers = 0;
            PlayerHealth.HasCheckpoint = false;

            SceneManager.LoadScene(playSceneName);
        }

        public void OnQuitPressed()
        {
            if (!string.IsNullOrEmpty(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                Application.Quit();
                Debug.Log("Quit Game!");
            }
        }
    }
}
