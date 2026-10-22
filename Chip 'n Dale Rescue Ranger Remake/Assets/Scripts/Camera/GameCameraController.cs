using UnityEngine;

namespace RescueRangers.CameraSystem
{
    public enum CameraScrollMode { Horizontal, Vertical, Free, Locked }

    public class GameCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Scroll Settings")]
        public CameraScrollMode currentMode = CameraScrollMode.Horizontal;
        public float lockedX = 0f;
        public float lockedY = 0f;

        [Header("Side View Offset")]
        [SerializeField] private float heightY = 0.8f;
        [SerializeField] private float distanceZ = -12f;

        [Header("Follow Smoothing")]
        [SerializeField] private float followSmoothTimeX = 0.12f;
        [SerializeField] private float followSmoothTimeY = 0.2f;
        [SerializeField] private float verticalFollowDeadzone = 1.5f;

        [Header("One-Way Scroll Settings")]
        [SerializeField] private float scrollUpDeadzone = 2.0f;

        [Header("Level Bounds")]
        public bool useBounds = true;
        public float minX = -50f;
        public float maxX = 50f;
        public float minY = 0f;
        public float maxY = 20f;

        [Header("One-Way Scroll")]
        public bool preventScrollLeft = false;
        public bool preventScrollRight = false;
        public bool preventScrollDown = false;

        [Header("Look Ahead")]
        [SerializeField] private float lookAheadDistance = 1.5f;
        [SerializeField] private float lookAheadSmoothTime = 0.3f;

        private float _velX, _velY, _velLookAhead;
        private float _currentLookAhead;
        private float _targetY;
        private RescueRangers.Player.PlayerController _playerController;

        private float _baseMinX, _baseMaxX, _baseMinY, _baseMaxY;

        private Vector3 _shakeOffset;
        private float _shakeTimer;
        private float _currentShakeMagnitude;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _playerController = target.GetComponentInParent<RescueRangers.Player.PlayerController>();
            if (_playerController == null) _playerController = target.GetComponent<RescueRangers.Player.PlayerController>();

            if (target != null)
            {
                _targetY = target.position.y;
            }
        }

        private void Awake()
        {
            _baseMinX = minX;
            _baseMaxX = maxX;
            _baseMinY = minY;
            _baseMaxY = maxY;

            transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            if (target != null)
            {
                SetTarget(target);
            }
        }

        private void Start()
        {
            if (target != null)
            {
                _targetY = target.position.y;
            }

            if (preventScrollDown)
            {
                minY = transform.position.y;
            }
        }

        public void AddShake(float duration, float magnitude)
        {
            _shakeTimer = duration;
            _currentShakeMagnitude = magnitude;
        }

        private void Update()
        {
            if (_shakeTimer > 0)
            {
                _shakeOffset = new Vector3(
                    Random.Range(-1f, 1f) * _currentShakeMagnitude,
                    Random.Range(-1f, 1f) * _currentShakeMagnitude,
                    0f
                );
                _shakeTimer -= Time.deltaTime;
            }
            else
            {
                _shakeOffset = Vector3.zero;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float newX = transform.position.x;
            float newY = transform.position.y;

            if (currentMode == CameraScrollMode.Locked)
            {
                newX = Mathf.SmoothDamp(transform.position.x, lockedX, ref _velX, followSmoothTimeX);
                newY = Mathf.SmoothDamp(transform.position.y, lockedY + heightY, ref _velY, followSmoothTimeY);
            }
            else
            {
                if (currentMode == CameraScrollMode.Horizontal || currentMode == CameraScrollMode.Free)
                {
                    float lookAheadTarget = _playerController != null ? _playerController.FacingDirection.x * lookAheadDistance : 0f;
                    _currentLookAhead = Mathf.SmoothDamp(_currentLookAhead, lookAheadTarget, ref _velLookAhead, lookAheadSmoothTime);
                    newX = Mathf.SmoothDamp(transform.position.x, target.position.x + _currentLookAhead, ref _velX, followSmoothTimeX);
                }
                else if (currentMode == CameraScrollMode.Vertical)
                {
                    newX = Mathf.SmoothDamp(transform.position.x, lockedX, ref _velX, followSmoothTimeX);
                }

                if (currentMode == CameraScrollMode.Vertical || currentMode == CameraScrollMode.Free || preventScrollDown)
                {
                    float targetYPos = transform.position.y;

                    if (preventScrollDown)
                    {
                        float yDiff = (target.position.y + heightY) - transform.position.y;

                        if (yDiff > scrollUpDeadzone)
                        {
                            targetYPos = transform.position.y + (yDiff - scrollUpDeadzone);
                        }
                    }
                    else
                    {
                        if (Mathf.Abs(target.position.y - _targetY) > verticalFollowDeadzone)
                        {
                            _targetY = target.position.y;
                        }
                        targetYPos = target.position.y + heightY;
                    }

                    if (useBounds)
                    {
                        targetYPos = Mathf.Min(targetYPos, maxY);
                    }

                    newY = Mathf.SmoothDamp(transform.position.y, targetYPos, ref _velY, followSmoothTimeY);

                    if (preventScrollDown && newY < transform.position.y)
                    {
                        newY = transform.position.y;
                        _velY = 0f;
                    }
                }
                else if (currentMode == CameraScrollMode.Horizontal)
                {
                    newY = Mathf.SmoothDamp(transform.position.y, lockedY + heightY, ref _velY, followSmoothTimeY);
                }
            }

            if (preventScrollLeft && newX < transform.position.x)
            {
                newX = transform.position.x;
                if (_velX < 0f) _velX = 0f;
            }
            if (preventScrollRight && newX > transform.position.x)
            {
                newX = transform.position.x;
                if (_velX > 0f) _velX = 0f;
            }
            if (preventScrollDown && newY < transform.position.y)
            {
                newY = transform.position.y;
                if (_velY < 0f) _velY = 0f;
            }

            Vector3 finalPos = new Vector3(newX, newY, target.position.z + distanceZ);

            if (useBounds)
            {
                finalPos.x = Mathf.Clamp(finalPos.x, minX, maxX);
                finalPos.y = Mathf.Clamp(finalPos.y, minY, maxY);

                if (finalPos.y >= maxY && _velY > 0f)
                {
                    _velY = 0f;
                }
            }

            transform.position = finalPos + _shakeOffset;
        }

        public void ApplyZoneSettings(CameraZone zone)
        {
            if (zone == null) return;

            currentMode = zone.zoneMode;

            if (currentMode == CameraScrollMode.Horizontal)
                lockedY = zone.lockAxisValue;

            if (currentMode == CameraScrollMode.Vertical)
                lockedX = zone.lockAxisValue;

            if (currentMode == CameraScrollMode.Locked)
            {
                lockedX = zone.lockedCameraPosition.x;
                lockedY = zone.lockedCameraPosition.y;
            }

            minX = _baseMinX;
            maxX = _baseMaxX;
            minY = _baseMinY;
            maxY = _baseMaxY;

            if (zone.overrideBounds)
            {
                minX = zone.newMinX;
                maxX = zone.newMaxX;
                minY = zone.newMinY;
                maxY = zone.newMaxY;
            }

            preventScrollLeft = zone.preventScrollLeft;
            preventScrollRight = zone.preventScrollRight;
            preventScrollDown = zone.preventScrollDown;

            if (!zone.overrideBounds)
            {
                if (preventScrollLeft)
                    minX = Mathf.Max(minX, transform.position.x);

                if (preventScrollRight)
                    maxX = Mathf.Min(maxX, transform.position.x);

                if (preventScrollDown)
                    minY = Mathf.Max(minY, transform.position.y);
            }

            if (minX > maxX) minX = maxX;
            if (minY > maxY) minY = maxY;

            _velX = 0f;
            _velY = 0f;
            _velLookAhead = 0f;

            if (target != null)
                _targetY = target.position.y;
        }

        public void SnapToTarget()
        {
            if (target == null) return;

            float newX = target.position.x;
            float newY = target.position.y + heightY;

            if (currentMode == CameraScrollMode.Locked)
            {
                newX = lockedX;
                newY = lockedY + heightY;
            }
            else
            {
                if (currentMode == CameraScrollMode.Vertical) newX = lockedX;
                if (currentMode == CameraScrollMode.Horizontal && !preventScrollDown) newY = lockedY + heightY;
            }

            _targetY = target.position.y;
            _currentLookAhead = 0f;
            _velX = 0f;
            _velY = 0f;
            _velLookAhead = 0f;

            Vector3 finalPos = new Vector3(newX, newY, target.position.z + distanceZ);

            if (useBounds)
            {
                finalPos.x = Mathf.Clamp(finalPos.x, minX, maxX);
                finalPos.y = Mathf.Clamp(finalPos.y, minY, maxY);
            }

            transform.position = finalPos;
        }
    }
}
