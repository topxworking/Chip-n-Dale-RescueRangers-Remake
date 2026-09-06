using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRangers.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Side-Scrolling Movement")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float airControlMultiplier = 0.7f;
        [SerializeField] private bool lockZPosition = true;
        [SerializeField] private float lockedZValue = 0f;

        [Header("Facing")]
        [SerializeField] private float facingRightYRotation = -90f;
        [SerializeField] private float facingLeftYRotation = 90f;
        [SerializeField] private float flipSmoothSpeed = 15f;

        [Header("Jump / Gravity")]
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float jumpHeight = 1.6f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [Range(0f, 1f)]
        [SerializeField] private float jumpCutMultiplier = 0.45f;
        [SerializeField] private float minJumpDuration = 0.08f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float groundCheckDistance = 0.3f;

        [Header("Crouch (กด S / ทิศลง)")]
        [SerializeField] private bool canCrouch = true;
        [Range(0.2f, 0.9f)]
        [SerializeField] private float crouchHeightRatio = 0.5f;
        [SerializeField] private float crouchInputThreshold = 0.5f;

        [Header("References")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Animator animator;

        private CharacterController _controller;
        private PlayerControls _controls;

        private Vector2 _moveInput;
        private Vector3 _velocity;
        private bool _isGrounded;
        private bool _facingRight = true;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _groundMaskWarningShown;
        private bool _jumpInProgress;
        private float _jumpTimer;
        private bool _jumpWasCut;

        private bool _isCrouching;
        private float _standingHeight;
        private Vector3 _standingCenter;

        public bool CanMove { get; set; } = true;
        public Vector3 FacingDirection => _facingRight ? Vector3.right : Vector3.left;
        public bool IsGrounded => _isGrounded;
        public bool IsCrouching => _isCrouching;
        public Vector2 MoveInput => _moveInput;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controls ??= new PlayerControls();

            if (modelRoot == null) modelRoot = transform;

            _standingHeight = _controller.height;
            _standingCenter = _controller.center;
        }

        private void OnEnable()
        {
            _controls.Player.Enable();
            _controls.Player.Move.performed += OnMove;
            _controls.Player.Move.canceled += OnMove;
            _controls.Player.Jump.performed += OnJump;
        }

        private void OnDisable()
        {
            _controls.Player.Move.performed -= OnMove;
            _controls.Player.Move.canceled -= OnMove;
            _controls.Player.Jump.performed -= OnJump;
            _controls.Player.Disable();
        }

        private void OnMove(InputAction.CallbackContext ctx) => _moveInput = ctx.ReadValue<Vector2>();

        private void OnJump(InputAction.CallbackContext ctx) => _jumpBufferTimer = jumpBufferTime;

        private void Update()
        {
            GroundCheck();
            HandleCrouch();
            HandleFacing();
            HandleSideScrollMovement();
            HandleGravityAndJump();

            if (animator != null)
            {
                animator.SetFloat("Speed", _isCrouching ? 0f : Mathf.Abs(_moveInput.x));
                animator.SetBool("IsGrounded", _isGrounded);
                animator.SetBool("IsCrouching", _isCrouching);
            }
        }

        private void HandleCrouch()
        {
            if (!canCrouch) return;

            bool wantsCrouch = _isGrounded && _moveInput.y <= -crouchInputThreshold;

            if (wantsCrouch == _isCrouching) return;

            _isCrouching = wantsCrouch;

            if (_isCrouching)
            {
                _controller.height = _standingHeight * crouchHeightRatio;
                _controller.center = new Vector3(_standingCenter.x,
                    _standingCenter.y - (_standingHeight - _controller.height) * 0.5f, _standingCenter.z);
            }
            else
            {
                _controller.height = _standingHeight;
                _controller.center = _standingCenter;
            }
        }

        private void GroundCheck()
        {
            LayerMask effectiveMask = groundMask.value == 0 ? ~0 : groundMask;
            if (groundMask.value == 0 && !_groundMaskWarningShown)
            {
                Debug.LogWarning($"[{nameof(PlayerController)}] ยังไม่ได้ตั้งค่า Ground Mask ใน Inspector " +
                                  "— ระบบจะตรวจจับพื้นจากทุก Layer ชั่วคราว แนะนำให้ตั้งค่า Layer พื้นให้ถูกต้อง", this);
                _groundMaskWarningShown = true;
            }

            Vector3 origin = transform.position + Vector3.up * (_controller.radius + 0.05f);
            bool sphereHit = Physics.SphereCast(origin, _controller.radius * 0.95f, Vector3.down,
                out _, _controller.radius + groundCheckDistance, effectiveMask, QueryTriggerInteraction.Ignore);

            _isGrounded = sphereHit || _controller.isGrounded;

            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_velocity.y < 0f) _velocity.y = -2f;
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }
        }

        private void HandleFacing()
        {
            if (Mathf.Abs(_moveInput.x) > 0.05f)
                _facingRight = _moveInput.x > 0f;

            float targetY = _facingRight ? facingRightYRotation : facingLeftYRotation;
            Quaternion targetRot = Quaternion.Euler(0f, targetY, 0f);
            modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRot, flipSmoothSpeed * Time.deltaTime);
        }

        private void HandleSideScrollMovement()
        {
            if (!CanMove)
            {
                _controller.Move(Vector3.up * _velocity.y * Time.deltaTime);
                return;
            }

            float control = _isGrounded ? 1f : airControlMultiplier;
            float horizontal = _isCrouching ? 0f : _moveInput.x * walkSpeed * control;

            Vector3 move = new Vector3(horizontal, _velocity.y, 0f);
            _controller.Move(move * Time.deltaTime);

            if (lockZPosition && !Mathf.Approximately(transform.position.z, lockedZValue))
            {
                Vector3 pos = transform.position;
                pos.z = lockedZValue;
                transform.position = pos;
            }
        }

        private void HandleGravityAndJump()
        {
            _jumpBufferTimer -= Time.deltaTime;

            bool canJumpNow = _coyoteTimer > 0f && !_isCrouching;
            bool wantsToJump = _jumpBufferTimer > 0f;

            if (wantsToJump && canJumpNow)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _jumpTimer = 0f;
                _jumpWasCut = false;
                _jumpInProgress = true;
            }

            if (_jumpInProgress)
            {
                _jumpTimer += Time.deltaTime;
                bool jumpHeld = _controls.Player.Jump.IsPressed();

                if (!jumpHeld && !_jumpWasCut && _velocity.y > 0f && _jumpTimer >= minJumpDuration)
                {
                    _velocity.y *= jumpCutMultiplier;
                    _jumpWasCut = true;
                }

                if (_velocity.y <= 0f) _jumpInProgress = false;
            }

            _velocity.y += gravity * Time.deltaTime;
        }

        public PlayerControls Controls => _controls ??= new PlayerControls();
    }
}
