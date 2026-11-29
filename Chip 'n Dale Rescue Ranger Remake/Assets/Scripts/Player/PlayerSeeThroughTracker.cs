using UnityEngine;

namespace RescueRangers.Player
{
    public class PlayerSeeThroughTracker : MonoBehaviour
    {
        [Tooltip("ปรับจุดศูนย์กลางวงกลมให้อยู่กลางลำตัวผู้เล่น")]
        [SerializeField] private Vector3 centerOffset = new Vector3(0f, 0.8f, 0f);

        private Camera _mainCam;
        private static readonly int PlayerScreenPosID = Shader.PropertyToID("_PlayerScreenPos");

        private void Start()
        {
            _mainCam = Camera.main;
        }

        private void LateUpdate()
        {
            if (_mainCam == null) return;

            // แปลงตำแหน่ง 3D ของผู้เล่นให้เป็นพิกัดบนหน้าจอ (0 ถึง 1)
            Vector3 viewportPos = _mainCam.WorldToViewportPoint(transform.position + centerOffset);

            // ส่งค่าเข้า Shader Graph ทุกตัวที่ใช้ตัวแปร _PlayerScreenPos
            Shader.SetGlobalVector(PlayerScreenPosID, new Vector2(viewportPos.x, viewportPos.y));
        }
    }
}
