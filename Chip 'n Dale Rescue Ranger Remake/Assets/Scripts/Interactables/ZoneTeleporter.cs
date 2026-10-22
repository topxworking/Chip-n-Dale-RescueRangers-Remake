using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using RescueRangers.Player;

namespace RescueRangers.Interactables
{
    [RequireComponent(typeof(Collider))]
    public class ZoneTeleporter : MonoBehaviour
    {
        [Header("Teleport Settings")]
        [SerializeField] private Transform destinationPoint;

        [Header("Fade Settings (เอฟเฟกต์เฟดดำ)")]
        [SerializeField] private Image blackFadeImage;
        [SerializeField] private float fadeDuration = 0.5f;

        private bool _isTeleporting = false;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(false);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") && !_isTeleporting)
            {
                StartCoroutine(TeleportRoutine(other.gameObject));
            }
        }

        private IEnumerator TeleportRoutine(GameObject player)
        {
            _isTeleporting = true;

            CharacterController cc = player.GetComponent<CharacterController>();

            if (blackFadeImage != null)
            {
                blackFadeImage.gameObject.SetActive(true);
                float elapsed = 0f;
                Color color = blackFadeImage.color;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
                    blackFadeImage.color = color;
                    yield return null;
                }
                color.a = 1f;
                blackFadeImage.color = color;
            }
            else
            {
                yield return new WaitForSeconds(0.2f);
            }

            if (cc != null) cc.enabled = false;
            player.transform.position = destinationPoint.position;
            if (cc != null) cc.enabled = true;

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null) health.SetSpawnPoint(destinationPoint);

            var cam = Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>();
            if (cam != null) cam.SnapToTarget();

            if (blackFadeImage != null)
            {
                float elapsed = 0f;
                Color color = blackFadeImage.color;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    color.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                    blackFadeImage.color = color;
                    yield return null;
                }
                color.a = 0f;
                blackFadeImage.color = color;
                blackFadeImage.gameObject.SetActive(false);
            }

            _isTeleporting = false;
        }
    }
}
