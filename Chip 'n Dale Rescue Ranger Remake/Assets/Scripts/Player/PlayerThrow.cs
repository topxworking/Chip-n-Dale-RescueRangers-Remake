using UnityEngine;
using UnityEngine.InputSystem;
using RescueRangers.Interactables;

namespace RescueRangers.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerThrow : MonoBehaviour
    {
        [Header("Pickup Settings")]
        [SerializeField] private float pickupRadius = 1.2f;
        [SerializeField] private Vector3 pickupOffset = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private LayerMask throwableMask;
        [SerializeField] private Transform holdPoint;

        [Header("Throw Settings")]
        [SerializeField] private Transform throwPoint;
        [SerializeField] private float throwSpeed = 14f;
        [Range(0.1f, 1f)]
        [SerializeField] private float upInputThreshold = 0.5f;

        [Header("Hide Under Held Item (ถือของแล้วกดหมอบ)")]
        [SerializeField] private Transform boxHidePoint;
        [SerializeField] private string hiddenLayerName = "Hidden";
        [SerializeField] private Renderer[] renderersToHide;

        [Header("Heavy Penalties")]
        [SerializeField] private float heavyJumpHeight = 2f;

        private PlayerController _player;

        private ThrowableBox _heldBox;
        private HeavyThrowableBox _heldHeavyBox;
        private ThrowableBall _heldBall;

        private bool _isHolding;
        private bool _isHidingUnderBox;
        private int _originalLayer;
        private int _hiddenLayer = -1;

        private float _originalJumpHeight;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _originalLayer = gameObject.layer;
            _hiddenLayer = LayerMask.NameToLayer(hiddenLayerName);

            _originalJumpHeight = _player.jumpHeight;
        }

        private void OnEnable()
        {
            _player.Controls.Player.PickupThrow.performed += OnPickupThrowPressed;
        }

        private void OnDisable()
        {
            _player.Controls.Player.PickupThrow.performed -= OnPickupThrowPressed;
        }

        private void OnPickupThrowPressed(InputAction.CallbackContext ctx)
        {
            if (_isHolding) ThrowHeldItem();
            else TryPickupNearestItem();
        }

        private void Update()
        {
            if (_isHolding)
            {
                if (_heldBox == null && _heldBall == null && _heldHeavyBox == null)
                {
                    if (_isHidingUnderBox) ExitBoxHide();
                    _isHolding = false;

                    _player.SetHoldingState(false);

                    RestorePlayerState();
                    return;
                }

                bool wantsHide = _player.IsCrouching;
                if (wantsHide && !_isHidingUnderBox) EnterBoxHide();
                else if (!wantsHide && _isHidingUnderBox) ExitBoxHide();
            }
            else if (_isHidingUnderBox)
            {
                ExitBoxHide();
            }
        }

        private void EnterBoxHide()
        {
            _isHidingUnderBox = true;

            if (boxHidePoint != null)
            {
                if (_heldBox != null) _heldBox.SetHolder(boxHidePoint);
                if (_heldHeavyBox != null) _heldHeavyBox.SetHolder(boxHidePoint);
                if (_heldBall != null) _heldBall.SetHolder(boxHidePoint);
            }

            if (_heldBox != null) _heldBox.SetDamageWhileHeld(true);
            if (_heldHeavyBox != null) _heldHeavyBox.SetDamageWhileHeld(true);
            if (_heldBall != null) _heldBall.SetDamageWhileHeld(true);

            gameObject.layer = _hiddenLayer != -1 ? _hiddenLayer : _originalLayer;
            SetRenderersVisible(false);
        }

        private void ExitBoxHide()
        {
            _isHidingUnderBox = false;

            if (holdPoint != null)
            {
                if (_heldBox != null) _heldBox.SetHolder(holdPoint);
                if (_heldHeavyBox != null) _heldHeavyBox.SetHolder(holdPoint);
                if (_heldBall != null) _heldBall.SetHolder(holdPoint);
            }

            if (_heldBox != null) _heldBox.SetDamageWhileHeld(false);
            if (_heldHeavyBox != null) _heldHeavyBox.SetDamageWhileHeld(false);
            if (_heldBall != null) _heldBall.SetDamageWhileHeld(false);

            gameObject.layer = _originalLayer;
            SetRenderersVisible(true);
        }

        private void SetRenderersVisible(bool visible)
        {
            foreach (var r in renderersToHide)
                if (r != null) r.enabled = visible;
        }

        private void TryPickupNearestItem()
        {
            Vector3 centerPos = transform.position + pickupOffset;
            Collider[] hits = Physics.OverlapSphere(centerPos, pickupRadius, throwableMask);

            ThrowableBox nearestBox = null;
            HeavyThrowableBox nearestHeavyBox = null;
            ThrowableBall nearestBall = null;
            float nearestDist = float.MaxValue;

            Vector3 facingDir = _player.FacingDirection.normalized;

            foreach (var hit in hits)
            {
                Vector3 dirToItem = (hit.transform.position - centerPos).normalized;

                if (Vector3.Dot(facingDir, dirToItem) > 0f)
                {
                    float d = Vector3.Distance(centerPos, hit.transform.position);

                    if (hit.TryGetComponent(out ThrowableBox box) && !box.IsHeld)
                    {
                        if (d < nearestDist) { nearestDist = d; nearestBox = box; nearestHeavyBox = null; nearestBall = null; }
                    }
                    else if (hit.TryGetComponent(out HeavyThrowableBox heavyBox) && !heavyBox.IsHeld)
                    {
                        if (d < nearestDist) { nearestDist = d; nearestHeavyBox = heavyBox; nearestBox = null; nearestBall = null; }
                    }
                    else if (hit.TryGetComponent(out ThrowableBall ball) && !ball.IsHeld)
                    {
                        if (d < nearestDist) { nearestDist = d; nearestBall = ball; nearestBox = null; nearestHeavyBox = null; }
                    }
                }
            }

            bool pickedUpSomething = false;

            if (nearestBox != null)
            {
                _heldBox = nearestBox;
                _heldBox.PickUp(holdPoint, gameObject);
                pickedUpSomething = true;

                if (_heldBox.IsHeavy) ApplyHeavyPenalties();
            }
            else if (nearestHeavyBox != null)
            {
                _heldHeavyBox = nearestHeavyBox;
                _heldHeavyBox.PickUp(holdPoint, gameObject);
                pickedUpSomething = true;
            }
            else if (nearestBall != null)
            {
                _heldBall = nearestBall;
                _heldBall.PickUp(holdPoint, gameObject);
                pickedUpSomething = true;
            }

            if (pickedUpSomething)
            {
                _isHolding = true;
                _player.SetHoldingState(true);
                _player.TriggerPickUpAnimation();

                if (RescueRangers.Audio.AudioManager.Instance != null)
                {
                    RescueRangers.Audio.AudioManager.Instance.PlayPickupItem();
                }
            }
        }

        private void ThrowHeldItem()
        {
            if (_heldBox == null && _heldBall == null && _heldHeavyBox == null)
            {
                _isHolding = false;
                _player.SetHoldingState(false);
                return;
            }

            if (_isHidingUnderBox) ExitBoxHide();

            Vector2 moveInput = _player.MoveInput;
            Vector3 throwDir = moveInput.y >= upInputThreshold ? Vector3.up : _player.FacingDirection;
            Vector3? releasePos = throwPoint != null ? throwPoint.position : (Vector3?)null;

            if (_heldBox != null) _heldBox.Throw(throwDir * throwSpeed, gameObject, releasePos);
            if (_heldHeavyBox != null) _heldHeavyBox.Throw(throwDir * throwSpeed, gameObject, releasePos);
            if (_heldBall != null) _heldBall.Throw(throwDir * throwSpeed, gameObject, releasePos);

            _heldBox = null;
            _heldHeavyBox = null;
            _heldBall = null;
            _isHolding = false;

            _player.SetHoldingState(false);
            _player.TriggerThrowAnimation();

            RestorePlayerState();

            if (RescueRangers.Audio.AudioManager.Instance != null)
            {
                RescueRangers.Audio.AudioManager.Instance.PlayThrow();
            }
        }

        private void ApplyHeavyPenalties()
        {
            _player.jumpHeight = heavyJumpHeight;
        }

        private void RestorePlayerState()
        {
            _player.jumpHeight = _originalJumpHeight;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 centerPos = transform.position + pickupOffset;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(centerPos, pickupRadius);

            if (Application.isPlaying && _player != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawRay(centerPos, _player.FacingDirection.normalized * pickupRadius);
            }
        }
    }
}
