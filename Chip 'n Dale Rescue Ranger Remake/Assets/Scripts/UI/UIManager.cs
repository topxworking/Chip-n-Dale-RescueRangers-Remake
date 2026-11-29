using UnityEngine;
using TMPro;
using UnityEngine.UI;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Health & Lives UI")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Image[] heartImages;
        [SerializeField] private Sprite fullHeartSprite;
        [SerializeField] private Sprite emptyHeartSprite;
        [SerializeField] private TextMeshProUGUI livesText;

        [Header("Collectibles UI")]
        [SerializeField] private TextMeshProUGUI starsText;
        [SerializeField] private TextMeshProUGUI flowersText;

        private int _stars = 0;
        private int _flowers = 0;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void OnEnable()
        {
            if (playerHealth == null)
                playerHealth = FindAnyObjectByType<PlayerHealth>();

            if (playerHealth == null) return;

            playerHealth.OnHealthChanged += UpdateHearts;
            playerHealth.OnLivesChanged += UpdateLives;
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                UpdateHearts(playerHealth.CurrentHealth, playerHealth.MaxHealth);
                UpdateLives(playerHealth.CurrentLives);
            }

            UpdateCollectiblesUI();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHearts;
                playerHealth.OnLivesChanged -= UpdateLives;
            }
        }

        private void UpdateHearts(int current, int max)
        {
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;

                if (i >= max)
                {
                    heartImages[i].enabled = false;
                    continue;
                }

                heartImages[i].enabled = true;
                heartImages[i].sprite = i < current ? fullHeartSprite : emptyHeartSprite;
            }
        }

        private void UpdateLives(int lives)
        {
            if (livesText != null)
            {
                livesText.text = $"P x {Mathf.Max(0, lives)}";
            }
        }

        public void SetStar(int amount)
        {
            _stars = amount;
            UpdateCollectiblesUI();
        }

        public void SetFlower(int amount)
        {
            _flowers = amount;
            UpdateCollectiblesUI();
        }

        public void AddStar(int amount = 1)
        {
            _stars += amount;

            if (_stars >= 100)
            {
                _stars -= 100;
            }

            UpdateCollectiblesUI();
        }

        public void AddFlower(int amount = 1)
        {
            _flowers += amount;
            UpdateCollectiblesUI();
        }

        private void UpdateCollectiblesUI()
        {
            if (starsText != null) starsText.text = $"S x {_stars}";
            if (flowersText != null) flowersText.text = $"F x {_flowers}";
        }
    }
}
