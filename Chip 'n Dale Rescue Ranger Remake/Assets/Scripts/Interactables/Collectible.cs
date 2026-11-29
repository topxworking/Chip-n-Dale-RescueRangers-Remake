using UnityEngine;
using RescueRangers.UI;
using RescueRangers.Player;

namespace RescueRangers.Interactables
{
    public enum CollectibleType
    {
        None,
        Star,
        Flower,
        Acorn,
        ExtraLifeStar
    }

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

                switch (itemType)
                {
                    case CollectibleType.None:
                        break;

                    case CollectibleType.Star:
                        PlayerHealth.GlobalStars += amount;
                        if (UIManager.Instance != null) UIManager.Instance.AddStar(amount);
                        break;

                    case CollectibleType.Flower:
                        PlayerHealth.GlobalFlowers += amount;
                        if (UIManager.Instance != null) UIManager.Instance.AddFlower(amount);
                        break;

                    case CollectibleType.Acorn:
                        if (health != null) health.Heal(amount);
                        break;

                    case CollectibleType.ExtraLifeStar:
                        if (health != null) health.AddLife(amount);
                        break;
                }

                if (collectEffectPrefab != null)
                    Instantiate(collectEffectPrefab, transform.position, Quaternion.identity);

                if (itemType != CollectibleType.None && RescueRangers.Audio.AudioManager.Instance != null)
                {
                    if (itemType == CollectibleType.Acorn || itemType == CollectibleType.ExtraLifeStar)
                        RescueRangers.Audio.AudioManager.Instance.PlayCollect();
                    else
                        RescueRangers.Audio.AudioManager.Instance.PlayCollect();
                }

                Destroy(gameObject);
            }
        }
    }
}
