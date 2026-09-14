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
        [SerializeField] private LayerMask throwableMask;
        [SerializeField] private Transform holdPoint;

        [Header("Throw Settings")]
        [SerializeField] private Transform throwPoint;
        [SerializeField] private float throwSpeed = 14f;
        [Range(0.1f, 1f)]
        [SerializeField] private float upInputThreshold = 0.5f;

        [Header("Hide Under Held Box (ถือกล่องแล้วกดหมอบ)")]
        [SerializeField] private Transform boxHidePoint;
        [SerializeField] private string hiddenLayerName = "Hidden";
        [SerializeField] private Renderer[] renderersToHide;

        private PlayerController _player;
        private ThrowableBox _heldBox;
        private bool _isHolding;
        private bool _isHidingUnderBox;
        private int _originalLayer;
        private int _hiddenLayer = -1;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _originalLayer = gameObject.layer;
            _hiddenLayer = LayerMask.NameToLayer(hiddenLayerName);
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
            if (_isHolding) ThrowHeldBox();
            else TryPickupNearestBox();
        }

        private void Update()
        {
            if (_isHolding)
            {
                if (_heldBox == null)
                {
                    if (_isHidingUnderBox) ExitBoxHide();
                    _isHolding = false;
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

            if (boxHidePoint != null && _heldBox != null)
                _heldBox.SetHolder(boxHidePoint);

            _heldBox?.SetDamageWhileHeld(true);

            gameObject.layer = _hiddenLayer != -1 ? _hiddenLayer : _originalLayer;
            SetRenderersVisible(false);
        }

        private void ExitBoxHide()
        {
            _isHidingUnderBox = false;

            if (holdPoint != null && _heldBox != null)
                _heldBox.SetHolder(holdPoint);

            _heldBox?.SetDamageWhileHeld(false);

            gameObject.layer = _originalLayer;
            SetRenderersVisible(true);
        }

        private void SetRenderersVisible(bool visible)
        {
            foreach (var r in renderersToHide)
                if (r != null) r.enabled = visible;
        }

        private void TryPickupNearestBox()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, pickupRadius, throwableMask);
            ThrowableBox nearest = null;
            float nearestDist = float.MaxValue;

            Vector3 facingDir = _player.FacingDirection.normalized;

            foreach (var hit in hits)
            {
                if (hit.TryGetComponent(out ThrowableBox box) && !box.IsHeld)
                {
                    Vector3 dirToBox = (hit.transform.position - transform.position).normalized;

                    if (Vector3.Dot(facingDir, dirToBox) > 0f)
                    {
                        float d = Vector3.Distance(transform.position, hit.transform.position);
                        if (d < nearestDist)
                        {
                            nearestDist = d;
                            nearest = box;
                        }
                    }
                }
            }

            if (nearest != null)
            {
                _heldBox = nearest;
                _heldBox.PickUp(holdPoint, gameObject);
                _isHolding = true;
            }
        }

        private void ThrowHeldBox()
        {
            if (_heldBox == null) { _isHolding = false; return; }

            if (_isHidingUnderBox) ExitBoxHide();

            Vector2 moveInput = _player.MoveInput;
            Vector3 throwDir = moveInput.y >= upInputThreshold ? Vector3.up : _player.FacingDirection;

            Vector3? releasePos = throwPoint != null ? throwPoint.position : (Vector3?)null;
            _heldBox.Throw(throwDir * throwSpeed, gameObject, releasePos);

            _heldBox = null;
            _isHolding = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, pickupRadius);

            if (Application.isPlaying && _player != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawRay(transform.position, _player.FacingDirection.normalized * pickupRadius);
            }
        }
    }
}
