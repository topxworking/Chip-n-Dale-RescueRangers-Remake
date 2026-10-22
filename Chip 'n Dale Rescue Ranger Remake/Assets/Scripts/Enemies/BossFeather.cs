using UnityEngine;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class BossFeather : MonoBehaviour
    {
        [SerializeField] private float fallSpeed = 5f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float destroyY = -15f;

        private void Update()
        {
            transform.position += Vector3.down * fallSpeed * Time.deltaTime;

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
