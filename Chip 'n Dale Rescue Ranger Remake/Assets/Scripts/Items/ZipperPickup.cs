using UnityEngine;

namespace RescueRangers.Items
{
    [RequireComponent(typeof(Collider))]
    public class ZipperPickup : MonoBehaviour
    {
        [SerializeField] private GameObject zipperPrefab;
        [SerializeField] private float bobHeight = 0.2f;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private GameObject collectEffectPrefab;
        [SerializeField] private AudioClip collectSfx;

        private Vector3 _startPos;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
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
            if (!other.CompareTag("Player")) return;

            GameObject zipperInstance = Instantiate(zipperPrefab, transform.position, Quaternion.identity);
            if (zipperInstance.TryGetComponent(out ZipperCompanion companion))
                companion.Activate(other.transform);

            if (collectEffectPrefab != null)
                Instantiate(collectEffectPrefab, transform.position, Quaternion.identity);

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayZipperCollect();
            }

            Destroy(gameObject);
        }
    }
}
