using UnityEngine;
using RescueRangers.Player;

namespace RescueRangers.Environment
{
    [RequireComponent(typeof(Collider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        [Tooltip("จุดที่ต้องการให้ผู้เล่นมาเกิดใหม่เมื่อตาย (ลาก Transform มาใส่)")]
        [SerializeField] private Transform newSpawnPoint;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null && newSpawnPoint != null)
                {
                    playerHealth.SetSpawnPoint(newSpawnPoint);
                    
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
