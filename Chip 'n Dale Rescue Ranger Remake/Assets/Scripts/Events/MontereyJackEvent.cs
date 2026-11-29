using UnityEngine;
using System.Collections;

namespace RescueRangers.Events
{
    public class MontereyJackEvent : MonoBehaviour
    {
        [Header("Audio Source (เสียงประกอบอีเวนต์)")]
        [Tooltip("ลาก AudioSource มาใส่ (หากเว้นว่าง ระบบจะสร้างแบบ 2D ให้อัตโนมัติเพื่อให้เสียงดังชัดเท่า Zipper)")]
        [SerializeField] private AudioSource sfxAudioSource;
        [Range(0f, 1.5f)]
        [SerializeField] private float sfxVolume = 1f;

        [Header("Trigger Settings")]
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private GameObject boxVisualToHide;
        [Tooltip("Particle เอฟเฟกต์ตอนชนเก็บกล่อง")]
        [SerializeField] private GameObject collectEffectPrefab;
        [SerializeField] private Vector3 collectEffectOffset = new Vector3(0f, 0.5f, 0f);
        [Tooltip("เสียงเฉพาะตอนเก็บกล่อง (หากเว้นว่างไว้ จะใช้เสียง PlayZipperCollect จาก AudioManager อัตโนมัติ)")]
        [SerializeField] private AudioClip collectSfx;
        private bool _hasTriggered = false;

        [Header("Cheese Settings")]
        [SerializeField] private GameObject cheeseObject;
        [SerializeField] private Transform cheeseSpawnPoint;
        [SerializeField] private float cheesePopHeight = 2f;
        [Tooltip("เสียงตอน Monty วิ่งชนเก็บชีส (หากเว้นว่างไว้ จะใช้เสียง PlayCollect จาก AudioManager อัตโนมัติ)")]
        [SerializeField] private AudioClip cheeseCollectSfx;

        [Header("Monterey Jack Settings")]
        [SerializeField] private GameObject montereyJack;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private Transform cheeseWaypoint;
        [SerializeField] private Transform wallWaypoint;
        [SerializeField] private Transform exitWaypoint;

        [Header("Wall & Door Settings")]
        [SerializeField] private Renderer wallRenderer;
        [SerializeField] private Material wallOpenMaterial;
        [SerializeField] private GameObject bossDoorTrigger;
        [Tooltip("เสียงตอน Monty วิ่งพุ่งชนประตู/กำแพง")]
        [SerializeField] private AudioClip wallCrashSfx;

        [Header("Camera Shake Settings")]
        [SerializeField] private float shakeDuration = 0.3f;
        [SerializeField] private float shakeMagnitude = 0.4f;

        private void Awake()
        {
            if (sfxAudioSource == null)
            {
                sfxAudioSource = GetComponent<AudioSource>();
                if (sfxAudioSource == null)
                {
                    sfxAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            sfxAudioSource.playOnAwake = false;
            sfxAudioSource.spatialBlend = 0f;
        }

        private void Start()
        {
            if (cheeseObject != null) cheeseObject.SetActive(false);
            if (montereyJack != null) montereyJack.SetActive(false);
            if (bossDoorTrigger != null) bossDoorTrigger.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_hasTriggered && other.CompareTag(playerTag))
            {
                _hasTriggered = true;

                if (collectEffectPrefab != null)
                {
                    Instantiate(collectEffectPrefab, transform.position + collectEffectOffset, Quaternion.identity);
                }

                if (collectSfx != null)
                {
                    PlaySfx(collectSfx);
                }
                else if (RescueRangers.Audio.AudioManager.Instance != null)
                {
                    RescueRangers.Audio.AudioManager.Instance.PlayZipperCollect();
                }

                if (TryGetComponent(out Collider col)) col.enabled = false;

                if (boxVisualToHide != null)
                {
                    Renderer[] renderers = boxVisualToHide.GetComponentsInChildren<Renderer>();
                    foreach (var r in renderers)
                    {
                        r.enabled = false;
                    }
                }

                StartCoroutine(PlayCutsceneRoutine());
            }
        }

        private IEnumerator PlayCutsceneRoutine()
        {
            if (cheeseObject != null && cheeseSpawnPoint != null)
            {
                cheeseObject.SetActive(true);
                Vector3 startPos = cheeseSpawnPoint.position;

                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * 2.5f;
                    float yOffset = Mathf.Sin(t * Mathf.PI) * cheesePopHeight;
                    cheeseObject.transform.position = startPos + (Vector3.up * yOffset);
                    yield return null;
                }
                cheeseObject.transform.position = startPos;
            }

            yield return new WaitForSeconds(0.5f);

            if (montereyJack != null && cheeseWaypoint != null)
            {
                montereyJack.SetActive(true);
                yield return StartCoroutine(RunToX(cheeseWaypoint.position.x));
            }

            if (cheeseCollectSfx != null)
            {
                PlaySfx(cheeseCollectSfx);
            }
            else if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayCollect();
            }

            if (cheeseObject != null) cheeseObject.SetActive(false);

            if (montereyJack != null && wallWaypoint != null)
            {
                yield return StartCoroutine(RunToX(wallWaypoint.position.x));
            }

            if (wallCrashSfx != null)
            {
                PlaySfx(wallCrashSfx);
            }

            if (wallRenderer != null && wallOpenMaterial != null)
            {
                wallRenderer.material = wallOpenMaterial;

                if (Camera.main != null && Camera.main.TryGetComponent(out RescueRangers.CameraSystem.GameCameraController camControl))
                {
                    camControl.AddShake(shakeDuration, shakeMagnitude);
                }
            }

            if (bossDoorTrigger != null)
            {
                bossDoorTrigger.SetActive(true);
            }

            if (montereyJack != null)
            {
                montereyJack.SetActive(false);
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null || sfxAudioSource == null) return;
            sfxAudioSource.PlayOneShot(clip, sfxVolume);
        }

        private IEnumerator RunToX(float targetX)
        {
            while (Mathf.Abs(montereyJack.transform.position.x - targetX) > 0.05f)
            {
                float currentY = montereyJack.transform.position.y;
                float currentZ = montereyJack.transform.position.z;

                Vector3 targetPos = new Vector3(targetX, currentY, currentZ);

                montereyJack.transform.position = Vector3.MoveTowards(montereyJack.transform.position, targetPos, runSpeed * Time.deltaTime);
                yield return null;
            }
        }
    }
}
