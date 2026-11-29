using UnityEngine;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class BossFeather : MonoBehaviour
    {
        [Header("Fall Settings")]
        [SerializeField] private float fallSpeed = 5f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float destroyY = -15f;

        [Header("Sway Settings (การแกว่ง)")]
        [Tooltip("ความกว้างของการแกว่งซ้ายขวา")]
        [SerializeField] private float swayAmplitude = 1.2f;
        [Tooltip("ความเร็วในการแกว่ง")]
        [SerializeField] private float swayFrequency = 3f;
        [Tooltip("องศาการเอียงของขนนกเวลาแกว่ง")]
        [SerializeField] private float swayRotationAngle = 20f;

        private float _startX;
        private float _timeAlive;

        private void Start()
        {
            _startX = transform.position.x;
        }

        private void Update()
        {
            _timeAlive += Time.deltaTime;

            float offsetX = Mathf.Sin(_timeAlive * swayFrequency) * swayAmplitude;

            float newY = transform.position.y - (fallSpeed * Time.deltaTime);

            transform.position = new Vector3(_startX + offsetX, newY, transform.position.z);

            float tiltZ = Mathf.Sin(_timeAlive * swayFrequency) * swayRotationAngle;
            transform.localRotation = Quaternion.Euler(0f, 0f, -tiltZ);

            if (transform.position.y < destroyY)
                Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage(damage);
                Destroy(gameObject);
            }
            else if (other.gameObject.layer == LayerMask.NameToLayer("Environment"))
            {
                Destroy(gameObject);
            }
        }
    }
}
