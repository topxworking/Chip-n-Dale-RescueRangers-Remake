using UnityEngine;

namespace RescueRangers.CameraSystem
{
    [RequireComponent(typeof(BoxCollider))]
    public class CameraRightBlocker : MonoBehaviour
    {
        private Camera _cam;
        private BoxCollider _col;
        private float _zOffset;

        private void Start()
        {
            _cam = Camera.main;
            _col = GetComponent<BoxCollider>();
            _zOffset = Mathf.Abs(_cam.transform.position.z - transform.position.z);
        }

        private void LateUpdate()
        {
            if (_cam == null) return;

            Vector3 rightEdge = _cam.ViewportToWorldPoint(new Vector3(1, 0.5f, _zOffset));

            transform.position = new Vector3(rightEdge.x + (_col.size.x / 2f), _cam.transform.position.y, transform.position.z);
        }
    }
}
