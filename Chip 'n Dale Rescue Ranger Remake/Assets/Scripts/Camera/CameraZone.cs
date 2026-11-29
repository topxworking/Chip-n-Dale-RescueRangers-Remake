using UnityEngine;

namespace RescueRangers.CameraSystem
{
    [RequireComponent(typeof(BoxCollider))]
    public class CameraZone : MonoBehaviour
    {
        [Header("Mode")]
        public CameraScrollMode zoneMode = CameraScrollMode.Horizontal;
        public float lockAxisValue = 0f;
        public Vector2 lockedCameraPosition;

        [Header("Transition Settings (การสมูทกล้อง)")]
        [Tooltip("เปิดเพื่อให้กล้องค่อยๆ เลื่อนไปยังกรอบใหม่หรือจุดที่ล็อคไว้")]
        public bool smoothTransition = true;
        [Tooltip("ความเร็วในการเลื่อนกล้องไปยังจุดใหม่ (ยิ่งมากยิ่งเร็ว)")]
        public float transitionSpeed = 5f;

        [Header("Direction Locks (ล็อคทิศทางอัตโนมัติ)")]
        [Tooltip("ติ๊กเพื่อล็อคไม่ให้กล้องถอยซ้ายจากจุดที่เดินชน Trigger")]
        public bool preventScrollLeft = false;
        [Tooltip("ติ๊กเพื่อล็อคไม่ให้กล้องเลื่อนขวาจากจุดที่เดินชน Trigger")]
        public bool preventScrollRight = false;
        [Tooltip("ติ๊กเพื่อล็อคไม่ให้กล้องร่วงลงจากจุดที่เดินชน Trigger")]
        public bool preventScrollDown = false;

        [Header("Override Bounds (กำหนดเอง)")]
        public bool overrideBounds = false;
        public float newMinX = -50f;
        public float newMaxX = 50f;
        public float newMinY = 0f;
        public float newMaxY = 20f;

        [HideInInspector] public Vector3 entryCameraPosition;

        private GameCameraController _cameraController;

        private void Start()
        {
            _cameraController = FindFirstObjectByType<GameCameraController>();
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") && _cameraController != null)
            {
                if (Camera.main != null)
                {
                    entryCameraPosition = Camera.main.transform.position;
                }

                _cameraController.ApplyZoneSettings(this);

                if (Time.timeSinceLevelLoad < 0.2f)
                {
                    _cameraController.SnapToTarget();
                }
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col != null)
            {
                Gizmos.color = new Color(1, 1, 0, 0.2f);
                Gizmos.DrawCube(transform.position + col.center, col.size);
            }
        }
    }
}
