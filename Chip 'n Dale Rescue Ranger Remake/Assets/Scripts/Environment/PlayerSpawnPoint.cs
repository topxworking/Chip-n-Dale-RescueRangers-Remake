using UnityEngine;
using RescueRangers.Player;

namespace RescueRangers.Environment
{
    public class PlayerSpawnPoint : MonoBehaviour
    {
        private void Start()
        {
            if (PlayerHealth.HasCheckpoint)
            {
                return;
            }

            RescueRangers.Player.PlayerController player = FindFirstObjectByType<RescueRangers.Player.PlayerController>();

            if (player != null)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;

                player.transform.position = transform.position;

                if (cc != null) cc.enabled = true;

                RescueRangers.CameraSystem.GameCameraController cam = FindFirstObjectByType<RescueRangers.CameraSystem.GameCameraController>();
                if (cam != null)
                {
                    cam.SnapToTarget();
                }
            }
            else
            {
                Debug.LogWarning("[PlayerSpawnPoint] หาตัวละครผู้เล่นไม่เจอในฉากนี้!");
            }
        }
    }
}