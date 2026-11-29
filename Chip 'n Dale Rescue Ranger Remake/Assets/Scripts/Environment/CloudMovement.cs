using UnityEngine;

namespace RescueRangers.Environment
{
    public class CloudMovement : MonoBehaviour
    {
        public enum Direction
        {
            Left,
            Right
        }

        [Header("Cloud Settings")]
        public Direction moveDirection = Direction.Right;
        public float speed = 2f;

        [Header("Loop Boundaries (จุดหายและจุดเกิดใหม่)")]
        [Tooltip("จุดขอบซ้าย (จุดเกิดใหม่เมื่อไหลไปขวา / จุดหายเมื่อไหลไปซ้าย)")]
        public float leftEdgeX = -25f;
        [Tooltip("จุดขอบขวา (จุดหายเมื่อไหลไปขวา / จุดเกิดใหม่เมื่อไหลไปซ้าย)")]
        public float rightEdgeX = 25f;

        [Header("Optional Transform Markers (ไม่บังคับ)")]
        [Tooltip("หากลากวัตถุมาใส่ ระบบจะใช้ตำแหน่ง X ของวัตถุนี้แทนตัวเลขด้านบน")]
        public Transform leftEdgePoint;
        public Transform rightEdgePoint;

        private float LeftBound => leftEdgePoint != null ? leftEdgePoint.position.x : leftEdgeX;
        private float RightBound => rightEdgePoint != null ? rightEdgePoint.position.x : rightEdgeX;

        private void Update()
        {
            float direction = moveDirection == Direction.Right ? 1f : -1f;

            transform.Translate(
                Vector3.right * direction * speed * Time.deltaTime,
                Space.World
            );

            CheckLoopBounds();
        }

        private void CheckLoopBounds()
        {
            Vector3 pos = transform.position;

            if (moveDirection == Direction.Right && pos.x >= RightBound)
            {
                pos.x = LeftBound;
                transform.position = pos;
            }
            else if (moveDirection == Direction.Left && pos.x <= LeftBound)
            {
                pos.x = RightBound;
                transform.position = pos;
            }
        }

        private void OnDrawGizmosSelected()
        {
            float y = transform.position.y;
            float z = transform.position.z;

            Vector3 leftPos = new Vector3(LeftBound, y, z);
            Vector3 rightPos = new Vector3(RightBound, y, z);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(leftPos + Vector3.up * 3f, leftPos + Vector3.down * 3f);

            Gizmos.color = Color.red;
            Gizmos.DrawLine(rightPos + Vector3.up * 3f, rightPos + Vector3.down * 3f);

            Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
            Gizmos.DrawLine(leftPos, rightPos);
        }
    }
}
