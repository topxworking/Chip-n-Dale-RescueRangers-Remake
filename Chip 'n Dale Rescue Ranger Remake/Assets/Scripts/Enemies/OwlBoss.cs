using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RescueRangers.Core;
using RescueRangers.Player;

namespace RescueRangers.Enemies
{
    [RequireComponent(typeof(Collider))]
    public class OwlBoss : MonoBehaviour, IDamageable
    {
        private enum State { Idle, Zigzag, Diving, GroundSlam, Returning, Defeated }

        [Header("Animation")]
        [SerializeField] private Animator animator;
        [Tooltip("ชื่อ Parameter ใน Animator สำหรับท่าพุ่งกระแทกพื้น (รองรับทั้งแบบ Bool และ Trigger)")]
        [SerializeField] private string diveAnimParam = "IsDiving";

        [Header("Activation")]
        [Tooltip("ระยะตรวจจับ หากผู้เล่นอยู่ในระยะ บอสจะเริ่มทำงาน")]
        [SerializeField] private float activationRadius = 12f;
        [Tooltip("เพลง BGM ตอนสู้กับบอส (ปล่อยว่างไว้หากใช้เพลงเดิมของด่าน)")]
        [SerializeField] private AudioClip bossBgmClip;

        [Header("Health & Defeat VFX")]
        [SerializeField] private int maxHealth = 5;
        [SerializeField] private GameObject hitEffectPrefab;
        [SerializeField] private GameObject defeatEffectPrefab;
        [Tooltip("เลื่อนตำแหน่ง VFX มาด้านหน้ากล้อง (ค่าติดลบ = เข้าใกล้กล้องมากขึ้น ป้องกันฉากหลังบัง)")]
        [SerializeField] private float vfxZOffset = -1.5f;

        [Header("I-Frames & Highlight Flash (อมตะ & กระพริบขาว)")]
        [Tooltip("ระยะเวลาอมตะ/คูลดาวน์ก่อนจะโดนดาเมจครั้งต่อไป (วินาที)")]
        [SerializeField] private float invulnerabilityDuration = 1.5f;
        [SerializeField] private float flashInterval = 0.1f;
        [Tooltip("ลาก Material สีขาวล้วน (ตัวเดียวกับใน PlayerHealth) มาใส่")]
        [SerializeField] private Material whiteFlashMaterial;
        [Tooltip("ลาก Renderer ของบอสมาใส่ (หากปล่อยว่าง ระบบจะดึงให้อัตโนมัติ)")]
        [SerializeField] private Renderer[] bossRenderers;

        [Header("Movement (Zigzag)")]
        [SerializeField] private float horizontalSpeed = 4f;
        [Tooltip("ความสูงของการบินขึ้นลง")]
        [SerializeField] private float verticalAmplitude = 1.5f;
        [Tooltip("ความเร็วในการบินขึ้นลง")]
        [SerializeField] private float verticalFrequency = 3f;
        [Tooltip("ระยะบินซ้าย-ขวา รวมทั้งหมด")]
        [SerializeField] private float movementWidth = 8f;

        [Header("Attack (Feather)")]
        [SerializeField] private GameObject featherPrefab;
        [SerializeField] private Transform featherSpawnPoint;
        [SerializeField] private float featherDropInterval = 2f;

        [Header("Attack (Dive)")]
        [SerializeField] private float diveSpeed = 12f;
        [SerializeField] private float returnSpeed = 6f;
        [Tooltip("พุ่งลงมาทุกๆ กี่วินาที")]
        [SerializeField] private float diveDelay = 5f;
        [Tooltip("ระยะเวลาที่ค้างท่ากระแทกอยู่บนพื้นก่อนบินกลับขึ้นด้านบน (วินาที)")]
        [SerializeField] private float groundSlamPause = 0.25f;
        [Tooltip("ตำแหน่งแกน Y ของพื้น (ตั้งให้พอดีกับพื้นด่าน)")]
        [SerializeField] private float groundY = 0f;

        [Header("Contact Damage")]
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private float contactRadius = 1.2f;
        [SerializeField] private LayerMask playerMask;

        [Header("Defeat & Scene Transition")]
        [Tooltip("เพลงที่จะเล่นตอนบอสตาย (ระบบจะรอจนเพลงเล่นจบก่อนเปลี่ยนฉาก)")]
        [SerializeField] private AudioClip defeatMusic;
        [SerializeField] private Image fadeOverlayImage;
        [SerializeField] private float fadeDuration = 1.5f;
        [Tooltip("ชื่อ Scene ถัดไปเมื่อชนะบอส (เช่น BonusRoom)")]
        [SerializeField] private string nextSceneName = "BonusRoom";

        private State _state = State.Idle;
        private int _currentHealth;
        private Vector3 _startPosition;
        private float _timeSinceStart;
        private float _featherTimer;
        private float _diveTimer;
        private float _slamTimer;
        private float _moveDirection = 1f;
        private float _contactTimer;
        private bool _isInvulnerable;

        private Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();

        public float InvulnerabilityDuration => invulnerabilityDuration;
        public bool IsInvulnerable => _isInvulnerable;
        public bool IsDefeated => _state == State.Defeated;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _startPosition = transform.position;

            _featherTimer = featherDropInterval;
            _diveTimer = diveDelay;

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            GetComponent<Collider>().isTrigger = true;

            Renderer[] sourceRenderers = (bossRenderers != null && bossRenderers.Length > 0)
                ? bossRenderers
                : GetComponentsInChildren<Renderer>();

            List<Renderer> validRenderers = new List<Renderer>();
            foreach (var r in sourceRenderers)
            {
                if (r == null || r is ParticleSystemRenderer || r.GetComponent<ParticleSystem>() != null) continue;
                validRenderers.Add(r);
                _originalMaterials[r] = r.sharedMaterials;
            }
            bossRenderers = validRenderers.ToArray();
        }

        private void Update()
        {
            if (_state == State.Defeated) return;

            switch (_state)
            {
                case State.Idle:
                    CheckActivation();
                    break;
                case State.Zigzag:
                    DoZigzag();
                    HandleAttacks();
                    break;
                case State.Diving:
                    DoDive();
                    break;
                case State.GroundSlam:
                    DoGroundSlam();
                    break;
                case State.Returning:
                    DoReturn();
                    break;
            }

            CheckContactDamage();
            if (_contactTimer > 0) _contactTimer -= Time.deltaTime;
        }

        private void CheckActivation()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, activationRadius, playerMask);
            if (hits.Length > 0)
            {
                _state = State.Zigzag;
                _timeSinceStart = 0f;

                if (bossBgmClip != null && RescueRangers.Audio.AudioManager.Instance != null)
                {
                    RescueRangers.Audio.AudioManager.Instance.SetSceneBGM(bossBgmClip);
                }
            }
        }

        private void DoZigzag()
        {
            _timeSinceStart += Time.deltaTime;

            float newX = transform.position.x + (_moveDirection * horizontalSpeed * Time.deltaTime);
            if (Mathf.Abs(newX - _startPosition.x) > movementWidth / 2f)
            {
                _moveDirection *= -1f;
                newX = transform.position.x;
            }

            float newY = _startPosition.y + Mathf.Sin(_timeSinceStart * verticalFrequency) * verticalAmplitude;

            transform.position = new Vector3(newX, newY, transform.position.z);
        }

        private void HandleAttacks()
        {
            _featherTimer -= Time.deltaTime;
            if (_featherTimer <= 0f)
            {
                _featherTimer = featherDropInterval;
                DropFeather();
            }

            _diveTimer -= Time.deltaTime;
            if (_diveTimer <= 0f)
            {
                _state = State.Diving;
                SetDiveAnimation(true);
            }
        }

        private void DropFeather()
        {
            if (featherPrefab != null && featherSpawnPoint != null)
            {
                Instantiate(featherPrefab, featherSpawnPoint.position, Quaternion.identity);
            }
        }

        private void DoDive()
        {
            transform.position += Vector3.down * diveSpeed * Time.deltaTime;

            if (transform.position.y <= groundY)
            {
                transform.position = new Vector3(transform.position.x, groundY, transform.position.z);

                if (Camera.main != null)
                {
                    var cam = Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>();
                    if (cam != null)
                    {
                        cam.AddShake(0.25f, 0.4f);
                    }
                }

                if (groundSlamPause > 0f)
                {
                    _slamTimer = groundSlamPause;
                    _state = State.GroundSlam;
                }
                else
                {
                    SetDiveAnimation(false);
                    _state = State.Returning;
                }
            }
        }

        private void DoGroundSlam()
        {
            _slamTimer -= Time.deltaTime;
            if (_slamTimer <= 0f)
            {
                SetDiveAnimation(false);
                _state = State.Returning;
            }
        }

        private void DoReturn()
        {
            Vector3 targetPos = new Vector3(transform.position.x, _startPosition.y, transform.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, returnSpeed * Time.deltaTime);

            if (Mathf.Abs(transform.position.y - _startPosition.y) < 0.1f)
            {
                _timeSinceStart = 0f;
                _diveTimer = diveDelay;
                _featherTimer = featherDropInterval;
                _state = State.Zigzag;
            }
        }

        private void SetDiveAnimation(bool isDiving)
        {
            if (animator == null || string.IsNullOrEmpty(diveAnimParam)) return;

            foreach (var param in animator.parameters)
            {
                if (param.name != diveAnimParam) continue;

                if (param.type == AnimatorControllerParameterType.Bool)
                {
                    animator.SetBool(diveAnimParam, isDiving);
                }
                else if (param.type == AnimatorControllerParameterType.Trigger && isDiving)
                {
                    animator.SetTrigger(diveAnimParam);
                }
                break;
            }
        }

        public void TakeDamage(int amount)
        {
            if (_state == State.Defeated || _isInvulnerable) return;

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayHitEnemy();
            }

            _currentHealth -= amount;
            if (_currentHealth <= 0)
            {
                Defeat();
            }
            else
            {
                if (hitEffectPrefab != null)
                {
                    Vector3 spawnPos = transform.position + new Vector3(0f, 0f, vfxZOffset);
                    GameObject vfx = Instantiate(hitEffectPrefab, spawnPos, Quaternion.identity);
                    ParticleSystem ps = vfx.GetComponentInChildren<ParticleSystem>();
                    if (ps != null) ps.Play(true);
                }

                StartCoroutine(HighlightFlashRoutine());
            }
        }

        private IEnumerator HighlightFlashRoutine()
        {
            _isInvulnerable = true;
            float elapsed = 0f;
            bool isFlashedWhite = true;

            while (elapsed < invulnerabilityDuration)
            {
                SetWhiteFlash(isFlashedWhite);
                isFlashedWhite = !isFlashedWhite;

                float waitTime = Mathf.Min(flashInterval, invulnerabilityDuration - elapsed);
                yield return new WaitForSeconds(waitTime);
                elapsed += waitTime;
            }

            SetWhiteFlash(false);
            _isInvulnerable = false;
        }

        private void SetWhiteFlash(bool flashWhite)
        {
            foreach (var r in bossRenderers)
            {
                if (r == null || !_originalMaterials.ContainsKey(r)) continue;

                if (flashWhite && whiteFlashMaterial != null)
                {
                    Material[] flashMats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < flashMats.Length; i++) flashMats[i] = whiteFlashMaterial;
                    r.sharedMaterials = flashMats;
                }
                else
                {
                    r.sharedMaterials = _originalMaterials[r];
                }
            }
        }

        private void Defeat()
        {
            _state = State.Defeated;
            StopAllCoroutines();
            SetDiveAnimation(false);
            SetWhiteFlash(false);

            PlayerController pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                pc.CanMove = false;
            }

            BossFeather[] activeFeathers = FindObjectsByType<BossFeather>(FindObjectsSortMode.None);
            foreach (var feather in activeFeathers)
            {
                if (feather != null) Destroy(feather.gameObject);
            }

            if (defeatEffectPrefab != null)
            {
                Vector3 spawnPos = transform.position + new Vector3(0f, 0f, vfxZOffset);
                GameObject vfx = Instantiate(defeatEffectPrefab, spawnPos, Quaternion.identity);
                ParticleSystem ps = vfx.GetComponentInChildren<ParticleSystem>();
                if (ps != null) ps.Play(true);
            }

            if (Camera.main != null)
            {
                var cam = Camera.main.GetComponent<RescueRangers.CameraSystem.GameCameraController>();
                if (cam != null) cam.AddShake(0.35f, 0.5f);
            }

            foreach (var r in bossRenderers)
            {
                if (r != null) r.enabled = false;
            }

            foreach (var col in GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }

            StartCoroutine(DefeatSequenceRoutine());
        }

        private IEnumerator DefeatSequenceRoutine()
        {
            AudioSource[] allAudioSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            foreach (var audio in allAudioSources)
            {
                if (audio.loop && audio.isPlaying)
                {
                    audio.Stop();
                }
            }

            if (defeatMusic != null)
            {
                AudioSource musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.clip = defeatMusic;
                musicSource.loop = false;
                musicSource.Play();

                yield return new WaitForSeconds(defeatMusic.length);
            }
            else
            {
                yield return new WaitForSeconds(2.0f);
            }

            if (fadeOverlayImage != null)
            {
                fadeOverlayImage.gameObject.SetActive(true);
                float elapsed = 0f;
                Color startColor = fadeOverlayImage.color;
                startColor.a = 0f;
                fadeOverlayImage.color = startColor;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Clamp01(elapsed / fadeDuration);
                    fadeOverlayImage.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(fadeDuration);
            }

            PlayerHealth.HasCheckpoint = false;

            SceneManager.LoadScene(nextSceneName);
        }

        private void CheckContactDamage()
        {
            if (_contactTimer > 0f) return;
            Collider[] hits = Physics.OverlapSphere(transform.position, contactRadius, playerMask);
            foreach (var hit in hits)
            {
                var playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(contactDamage);
                    _contactTimer = 1f;
                    break;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, activationRadius);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, contactRadius);

            Gizmos.color = Color.red;
            Vector3 center = Application.isPlaying ? _startPosition : transform.position;
            Gizmos.DrawLine(center - Vector3.right * (movementWidth / 2f), center + Vector3.right * (movementWidth / 2f));

            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, new Vector3(transform.position.x, groundY, transform.position.z));
        }
    }
}
