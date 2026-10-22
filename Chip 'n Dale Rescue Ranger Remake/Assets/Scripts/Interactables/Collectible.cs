using UnityEngine;
using RescueRangers.UI;
using RescueRangers.Player;

namespace RescueRangers.Interactables
{
    public enum CollectibleType { Star, Flower }

    [RequireComponent(typeof(Collider))]
    public class Collectible : MonoBehaviour
    {
        [Header("Collectible Settings")]
        [SerializeField] private CollectibleType itemType = CollectibleType.Star;
        [SerializeField] private int amount = 1;
        [SerializeField] private GameObject collectEffectPrefab;
        [SerializeField] private float bobHeight = 0.2f;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float rotateSpeed = 90f;

        private Vector3 _startPos;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            _startPos = transform.position;
        }

        private void Update()
        {
            float y = _startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
                if (health != null && health.IsDead) return;

                if (itemType == CollectibleType.Star)
                    PlayerHealth.GlobalStars += amount;
                else if (itemType == CollectibleType.Flower)
                    PlayerHealth.GlobalFlowers += amount;

                if (UIManager.Instance != null)
                {
                    if (itemType == CollectibleType.Star)
                        UIManager.Instance.AddStar(amount);
                    else if (itemType == CollectibleType.Flower)
                        UIManager.Instance.AddFlower(amount);
                }

                if (collectEffectPrefab != null)
                    Instantiate(collectEffectPrefab, transform.position, Quaternion.identity);

                RescueRangers.Audio.AudioManager.Instance.PlayCollect();
                Destroy(gameObject);
            }
        }
    }
}
