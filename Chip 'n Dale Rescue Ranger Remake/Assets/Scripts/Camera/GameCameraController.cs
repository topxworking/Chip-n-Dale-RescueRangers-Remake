using UnityEngine;

namespace RescueRangers.CameraSystem
{
    public class GameCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Side View Offset")]
        [SerializeField] private float distanceZ = -12f;
        [SerializeField] private float heightY = 2f;

        [Header("Follow Smoothing")]
        [SerializeField] private float followSmoothTimeX = 0.12f;
        [SerializeField] private float followSmoothTimeY = 0.2f;
        [SerializeField] private float verticalFollowDeadzone = 1.5f;

        [Header("Level Bounds (Optional)")]
        [SerializeField] private bool useBounds = false;
        [SerializeField] private float minX = -50f;
        [SerializeField] private float maxX = 50f;
        [SerializeField] private float minY = 0f;
        [SerializeField] private float maxY = 20f;

        [Header("Look Ahead")]
        [SerializeField] private float lookAheadDistance = 1.5f;
        [SerializeField] private float lookAheadSmoothTime = 0.3f;

        private float _velX, _velY, _velLookAhead;
        private float _currentLookAhead;
        private float _targetY;
        private RescueRangers.Player.PlayerController _playerController;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _playerController = target.GetComponentInParent<RescueRangers.Player.PlayerController>();
            if (_playerController == null) _playerController = target.GetComponent<RescueRangers.Player.PlayerController>();

            _targetY = target.position.y;
            Vector3 startPos = new Vector3(target.position.x, target.position.y + heightY, target.position.z + distanceZ);
            transform.position = startPos;
        }

        private void Awake()
        {
            transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            if (target != null) SetTarget(target);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float lookAheadTarget = 0f;
            if (_playerController != null)
                lookAheadTarget = _playerController.FacingDirection.x * lookAheadDistance;

            _currentLookAhead = Mathf.SmoothDamp(_currentLookAhead, lookAheadTarget, ref _velLookAhead, lookAheadSmoothTime);

            float desiredX = target.position.x + _currentLookAhead;
            float newX = Mathf.SmoothDamp(transform.position.x, desiredX, ref _velX, followSmoothTimeX);

            if (Mathf.Abs(target.position.y - _targetY) > verticalFollowDeadzone)
                _targetY = target.position.y;

            float newY = Mathf.SmoothDamp(transform.position.y, _targetY + heightY, ref _velY, followSmoothTimeY);

            float fixedZ = target.position.z + distanceZ;

            Vector3 finalPos = new Vector3(newX, newY, fixedZ);

            if (useBounds)
            {
                finalPos.x = Mathf.Clamp(finalPos.x, minX, maxX);
                finalPos.y = Mathf.Clamp(finalPos.y, minY, maxY);
            }

            transform.position = finalPos;
        }
    }
}
