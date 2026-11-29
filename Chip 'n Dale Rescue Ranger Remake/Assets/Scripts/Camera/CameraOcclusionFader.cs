using System.Collections.Generic;
using UnityEngine;

namespace RescueRangers.CameraSystem
{
    public class CameraOcclusionFader : MonoBehaviour
    {
        [Header("Target & Detection")]
        [Tooltip("ลากตัวละคร Player มาใส่ (หรือปล่อยว่างไว้ให้หาอัตโนมัติ)")]
        [SerializeField] private Transform target;
        [Tooltip("ปรับจุดเล็งให้สูงขึ้นมาตรงกลางลำตัวละคร")]
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.8f, 0f);
        [Tooltip("ความหนาของลำแสงที่ยิงเช็ค (ยิ่งกว้างยิ่งจางเผื่อรอบตัวละคร)")]
        [SerializeField] private float checkRadius = 0.8f;
        [Tooltip("เลือก Layer ของใบไม้/ฉากหน้าที่ต้องการให้จาง (Occluder)")]
        [SerializeField] private LayerMask occluderMask;

        [Header("Fade Settings")]
        [Range(0f, 1f)]
        [Tooltip("ความทึบที่เหลืออยู่ตอนบังตัวละคร (0.2 = จางเห็นตัวละครชัด)")]
        [SerializeField] private float fadedOpacity = 0.25f;
        [SerializeField] private float fadeSpeed = 8f;

        private readonly Dictionary<Renderer, float> _currentOpacities = new Dictionary<Renderer, float>();
        private readonly HashSet<Renderer> _currentlyBlocking = new HashSet<Renderer>();
        private readonly List<Renderer> _renderersToRemove = new List<Renderer>();
        private MaterialPropertyBlock _propBlock;

        private static readonly int OpacityPropertyID = Shader.PropertyToID("_Opacity");

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
        }

        private void Start()
        {
            if (target == null)
            {
                var player = FindFirstObjectByType<RescueRangers.Player.PlayerController>();
                var ninja = FindFirstObjectByType<RescueRangers.Enemies.NinjaSquirrelEnemy>();
                if (player != null) target = ninja.transform;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            _currentlyBlocking.Clear();

            Vector3 targetPos = target.position + targetOffset;
            Vector3 direction = targetPos - transform.position;
            float distance = direction.magnitude;

            RaycastHit[] hits = Physics.SphereCastAll(
                transform.position,
                checkRadius,
                direction.normalized,
                distance,
                occluderMask,
                QueryTriggerInteraction.Collide
            );

            foreach (var hit in hits)
            {
                Renderer[] renderers = hit.collider.GetComponentsInChildren<Renderer>();
                foreach (var rend in renderers)
                {
                    if (rend == null) continue;
                    _currentlyBlocking.Add(rend);
                    if (!_currentOpacities.ContainsKey(rend))
                    {
                        _currentOpacities[rend] = 1f;
                    }
                }
            }

            _renderersToRemove.Clear();
            var keys = new List<Renderer>(_currentOpacities.Keys);

            foreach (var rend in keys)
            {
                if (rend == null)
                {
                    _renderersToRemove.Add(rend);
                    continue;
                }

                float targetOpacity = _currentlyBlocking.Contains(rend) ? fadedOpacity : 1f;
                float newOpacity = Mathf.MoveTowards(_currentOpacities[rend], targetOpacity, fadeSpeed * Time.deltaTime);
                _currentOpacities[rend] = newOpacity;

                rend.GetPropertyBlock(_propBlock);
                _propBlock.SetFloat(OpacityPropertyID, newOpacity);
                rend.SetPropertyBlock(_propBlock);

                if (Mathf.Approximately(newOpacity, 1f) && !_currentlyBlocking.Contains(rend))
                {
                    _renderersToRemove.Add(rend);
                }
            }

            foreach (var rend in _renderersToRemove)
            {
                _currentOpacities.Remove(rend);
            }
        }
    }
}
