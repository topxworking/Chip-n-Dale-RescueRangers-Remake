using UnityEngine;

namespace RescueRangers.Environment
{
    public class ParallaxLayer : MonoBehaviour
    {
        [Header("Parallax Settings")]
        [Tooltip("สัดส่วนการเคลื่อนที่ตามกล้องแกน X\n0 = ไม่ตามกล้อง (ระยะผู้เล่น)\n1 = ตามกล้อง 100% (ไกลสุดขอบฟ้า)")]
        [Range(0f, 1f)]
        [SerializeField] private float parallaxFactorX = 0.5f;

        [Tooltip("สัดส่วนการเคลื่อนที่ตามกล้องแกน Y (ตั้งเป็น 0 ถ้ายากให้ขยับแค่ซ้ายขวา)")]
        [Range(0f, 1f)]
        [SerializeField] private float parallaxFactorY = 0f;

        private Transform _cameraTransform;
        private Vector3 _lastCameraPosition;

        private void Start()
        {
            if (Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
                _lastCameraPosition = _cameraTransform.position;
            }
            else
            {
                Debug.LogWarning("[ParallaxObject3D] ไม่พบ Main Camera ในฉาก");
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;

            Vector3 deltaMovement = _cameraTransform.position - _lastCameraPosition;

            transform.position += new Vector3(
                deltaMovement.x * parallaxFactorX,
                deltaMovement.y * parallaxFactorY,
                0f
            );

            _lastCameraPosition = _cameraTransform.position;
        }
    }
}