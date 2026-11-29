using System.Collections;
using UnityEngine;

namespace RescueRangers.Interactables
{
    public enum DropTriggerMode
    {
        OnPickup,
        OnBreak,
        OnCollect,
        Spacial_Box
    }

    public class ItemContainer : MonoBehaviour
    {
        [Header("Drop Condition (เงื่อนไขการดรอป)")]
        [Tooltip("OnPickup = หยิบเพื่อดรอป | OnBreak = ปาแตกเพื่อดรอป | OnCollect = เก็บ/เดินชนเพื่อดรอป | Spacial_Box = เล่นควันซ้ำๆ แล้วไอเทมเด้งขึ้นลงเหมือนชีส")]
        [SerializeField] private DropTriggerMode triggerMode = DropTriggerMode.OnPickup;
        [SerializeField] private float bobHeight = 0.2f;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float rotateSpeed = 90f;

        [Header("Collect Effects (เอฟเฟกต์และเสียงตอนเก็บ)")]
        [SerializeField] private GameObject collectEffectPrefab;
        [SerializeField] private bool usePickupSound = false;

        [Header("Spacial Box Settings (ตั้งค่ากล่องพิเศษ)")]
        [Tooltip("Particle ควันที่จะเล่นซ้ำๆ ก่อนไอเทมดรอป")]
        [SerializeField] private GameObject smokeEffectPrefab;
        [Tooltip("ระยะเวลาที่เล่นควันซ้ำๆ ก่อนไอเทมจะโผล่ออกมา (วินาที)")]
        [SerializeField] private float smokeRepeatDuration = 1.2f;
        [Tooltip("ระยะห่างการเกิดควันแต่ละครั้ง (วินาที)")]
        [SerializeField] private float smokeInterval = 0.25f;
        [Tooltip("ความสูงที่ไอเทมเด้งขึ้นลงเหมือนชีส")]
        [SerializeField] private float popHeight = 2f;
        [Tooltip("ความเร็วในการเด้งขึ้นลง (2.5 = ความเร็วเดียวกับชีสของ Monty)")]
        [SerializeField] private float popSpeed = 2.5f;
        [Tooltip("เสียงตอนไอเทมเด้งออกมา (ไม่บังคับ)")]
        [SerializeField] private AudioClip popSound;

        [Header("Item to Drop")]
        [SerializeField] private GameObject dropItemPrefab;
        [Tooltip("ปรับตำแหน่งจุดเกิดของไอเทมเล็กน้อย (เช่น ยกขึ้นแกน Y เพื่อไม่ให้จมพื้น)")]
        [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 0.2f, 0f);

        private Vector3 _startPos;
        private bool _isQuitting = false;
        private bool _hasDropped = false;
        private bool _isCollected = false;

        private void OnApplicationQuit() => _isQuitting = true;

        private void Start()
        {
            _startPos = transform.position;
        }

        private void Update()
        {
            if (_isCollected) return;
            if (triggerMode != DropTriggerMode.OnCollect && triggerMode != DropTriggerMode.Spacial_Box) return;

            float y = _startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
        }

        private void OnTransformParentChanged()
        {
            if (triggerMode == DropTriggerMode.OnPickup && transform.parent != null && !_hasDropped)
            {
                DropItem();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCollected || !other.CompareTag("Player")) return;

            if (triggerMode == DropTriggerMode.OnCollect)
            {
                CollectAndDrop();
            }
            else if (triggerMode == DropTriggerMode.Spacial_Box)
            {
                TriggerSpacialBox();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_isCollected || !collision.gameObject.CompareTag("Player")) return;

            if (triggerMode == DropTriggerMode.OnCollect)
            {
                CollectAndDrop();
            }
            else if (triggerMode == DropTriggerMode.Spacial_Box)
            {
                TriggerSpacialBox();
            }
        }

        private void CollectAndDrop()
        {
            _isCollected = true;

            if (collectEffectPrefab != null)
                SpawnAutoDestroyEffect(collectEffectPrefab, transform.position);

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                if (usePickupSound)
                    RescueRangers.Audio.AudioManager.Instance.PlayCollect();
            }

            DropItem();
            Destroy(gameObject);
        }

        private void TriggerSpacialBox()
        {
            _isCollected = true;
            _hasDropped = true;

            if (collectEffectPrefab != null)
                SpawnAutoDestroyEffect(collectEffectPrefab, transform.position);

            if (RescueRangers.Audio.AudioManager.Instance != null && usePickupSound)
                RescueRangers.Audio.AudioManager.Instance.PlayCollect();

            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;

            foreach (var r in GetComponentsInChildren<Renderer>())
                r.enabled = false;

            StartCoroutine(SpacialBoxSequenceRoutine());
        }

        private IEnumerator SpacialBoxSequenceRoutine()
        {
            Vector3 dropBasePos = _startPos + spawnOffset;

            float elapsedSmoke = 0f;
            float interval = Mathf.Max(0.05f, smokeInterval);

            while (elapsedSmoke < smokeRepeatDuration)
            {
                if (smokeEffectPrefab != null)
                {
                    SpawnAutoDestroyEffect(smokeEffectPrefab, dropBasePos);
                }

                float wait = Mathf.Min(interval, smokeRepeatDuration - elapsedSmoke);
                yield return new WaitForSeconds(wait);
                elapsedSmoke += wait;
            }

            if (dropItemPrefab != null)
            {
                if (popSound != null)
                {
                    AudioSource.PlayClipAtPoint(popSound, dropBasePos);
                }

                GameObject droppedObj = Instantiate(dropItemPrefab, dropBasePos, Quaternion.identity);

                Rigidbody rb = droppedObj.GetComponent<Rigidbody>();
                bool originalKinematic = false;
                if (rb != null)
                {
                    originalKinematic = rb.isKinematic;
                    rb.isKinematic = true;
                }

                Collider[] itemColliders = droppedObj.GetComponentsInChildren<Collider>();
                foreach (var c in itemColliders) c.enabled = false;

                float t = 0f;
                while (t < 1f && droppedObj != null)
                {
                    t += Time.deltaTime * popSpeed;
                    float yOffset = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * popHeight;
                    droppedObj.transform.position = dropBasePos + (Vector3.up * yOffset);
                    yield return null;
                }

                if (droppedObj != null)
                {
                    droppedObj.transform.position = dropBasePos;

                    if (rb != null)
                        rb.isKinematic = originalKinematic;

                    foreach (var c in itemColliders)
                        if (c != null) c.enabled = true;
                }
            }

            Destroy(gameObject);
        }

        private void SpawnAutoDestroyEffect(GameObject prefab, Vector3 position)
        {
            GameObject vfx = Instantiate(prefab, position, Quaternion.identity);
            float destroyDelay = 1.5f;

            ParticleSystem ps = vfx.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.loop = false;
                destroyDelay = main.duration + main.startLifetime.constantMax;
            }

            Destroy(vfx, Mathf.Max(0.2f, destroyDelay));
        }

        public void DropItem()
        {
            if (_isQuitting || _hasDropped || dropItemPrefab == null) return;

            if (triggerMode == DropTriggerMode.Spacial_Box)
            {
                TriggerSpacialBox();
                return;
            }

            _hasDropped = true;
            Instantiate(dropItemPrefab, transform.position + spawnOffset, Quaternion.identity);
        }
    }
}
