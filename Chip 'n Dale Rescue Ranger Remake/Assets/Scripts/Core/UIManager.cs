using UnityEngine;
using UnityEngine.UI;
using RescueRangers.Player;

namespace RescueRangers.UI
{
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Image[] heartImages;
        [SerializeField] private Sprite fullHeartSprite;
        [SerializeField] private Sprite emptyHeartSprite;

        private void OnEnable()
        {
            if (playerHealth == null)
                playerHealth = FindAnyObjectByType<PlayerHealth>();

            if (playerHealth == null)
            {
                Debug.LogWarning($"[{nameof(UIManager)}] หา PlayerHealth ในฉากไม่เจอ ลาก reference ใส่เองใน Inspector", this);
                return;
            }

            playerHealth.OnHealthChanged += UpdateHearts;
        }

        private void Start()
        {
            if (playerHealth != null)
                UpdateHearts(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        private void OnDisable()
        {
            if (playerHealth != null)
                playerHealth.OnHealthChanged -= UpdateHearts;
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
    }
}