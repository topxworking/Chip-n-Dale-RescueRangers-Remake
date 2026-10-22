using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RescueRangers.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Side-Scrolling Movement")]
        [SerializeField] private float runSpeed = 6f;
        [SerializeField] private float airControlMultiplier = 0.7f;
        [SerializeField] private bool lockZPosition = true;
        [SerializeField] private float lockedZValue = 0f;

        [Header("Facing")]
        [SerializeField] private float facingRightYRotation = -90f;
        [SerializeField] private float facingLeftYRotation = 90f;
        [SerializeField] private float flipSmoothSpeed = 15f;

        [Header("Jump / Gravity")]
        [SerializeField] private float gravity = -50f;
        public float jumpHeight = 4f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [Range(0f, 1f)]
        [SerializeField] private float jumpCutMultiplier = 0.45f;
        [SerializeField] private float minJumpDuration = 0.08f;
        [SerializeField] private LayerMask headBumpMask;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float groundCheckDistance = 0.3f;

        [Header("Crouch (กด S / ทิศลง)")]
        [SerializeField] private bool canCrouch = true;
        [Range(0.2f, 0.9f)]
        [SerializeField] private float crouchHeightRatio = 0.5f;
        [SerializeField] private float crouchInputThreshold = 0.5f;

        [Header("Drop Through Platforms")]
        [SerializeField] private bool canDropThrough = true;
        [SerializeField] private LayerMask oneWayPlatformMask;
        [SerializeField] private float dropThroughDuration = 0.4f;
        [SerializeField] private float dropThroughRadius = 0.6f;
        [SerializeField] private bool canPassThroughFromBelow = true;

        [Header("Knockback (กระเด็นเมื่อโดนตี)")]
        [SerializeField] private float knockbackDuration = 0.3f;
        [SerializeField] private Vector2 knockbackForce = new Vector2(4f, 5f);

        [Header("References")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Animator animator;

        [Header("Effects")]
        [SerializeField] private ParticleSystem runParticleSystem;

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

        private bool _isKnockedBack;
        private float _knockbackTimer;

        private bool _isHolding;

        private readonly HashSet<Collider> _ignoredFromBelow = new HashSet<Collider>();
        private readonly List<Collider> _toRestore = new List<Collider>();
        private readonly HashSet<Collider> _dropThroughActive = new HashSet<Collider>();

        private bool _hasJumped;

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

        private void OnJump(InputAction.CallbackContext ctx)
        {
            if (_isKnockedBack) return;

            if (_isCrouching && canDropThrough)
                TryDropThroughPlatform();
            else
                _jumpBufferTimer = jumpBufferTime;
        }

        private void TryDropThroughPlatform()
        {
            Vector3 checkOrigin = transform.position + Vector3.down * (_controller.height * 0.5f);
            Collider[] hits = Physics.OverlapSphere(checkOrigin, dropThroughRadius, oneWayPlatformMask, QueryTriggerInteraction.Ignore);

            if (hits.Length == 0) return;

            foreach (var platformCollider in hits)
                StartCoroutine(TemporarilyIgnoreCollision(platformCollider));
        }

        private IEnumerator TemporarilyIgnoreCollision(Collider platformCollider)
        {
            _dropThroughActive.Add(platformCollider);
            platformCollider.enabled = false;
            yield return new WaitForSeconds(dropThroughDuration);

            if (platformCollider != null)
                platformCollider.enabled = true;
            _dropThroughActive.Remove(platformCollider);
        }

        private void HandlePassThroughFromBelow()
        {
            if (!canPassThroughFromBelow) return;

            Vector3 center = transform.position + _controller.center;
            float halfHeight = Mathf.Max(0f, _controller.height * 0.5f - _controller.radius);
            Vector3 top = center + Vector3.up * halfHeight;
            Vector3 bottom = center - Vector3.up * halfHeight;

            float checkRadius = _controller.radius + 0.15f;

            Collider[] hits = Physics.OverlapCapsule(bottom, top, checkRadius, oneWayPlatformMask, QueryTriggerInteraction.Ignore);
            var stillOverlapping = new HashSet<Collider>();

            float playerBottom = _controller.bounds.min.y;

            foreach (var col in hits)
            {
                if (col == null) continue;
                if (_dropThroughActive.Contains(col)) continue;

                stillOverlapping.Add(col);

                float platformTop = col.bounds.max.y;

                bool shouldIgnore = (playerBottom < platformTop - 0.15f) || (_velocity.y > 0f);

                if (shouldIgnore)
                {
                    if (_ignoredFromBelow.Add(col))
                        Physics.IgnoreCollision(_controller, col, true);
                }
                else if (_ignoredFromBelow.Remove(col))
                {
                    Physics.IgnoreCollision(_controller, col, false);
                }
            }

            _toRestore.Clear();
            foreach (var col in _ignoredFromBelow)
                if (col == null || !stillOverlapping.Contains(col)) _toRestore.Add(col);

            foreach (var col in _toRestore)
            {
                if (col != null) Physics.IgnoreCollision(_controller, col, false);
                _ignoredFromBelow.Remove(col);
            }
        }

        private void Update()
        {
            GroundCheck();

            if (_isKnockedBack)
            {
                _knockbackTimer -= Time.deltaTime;
                if (_knockbackTimer <= 0f)
                {
                    _isKnockedBack = false;
                    _velocity.x = 0f;
                }
            }
            else
            {
                HandleCrouch();
                HandlePassThroughFromBelow();
                HandleFacing();
            }

            HandleSideScrollMovement();
            HandleGravityAndJump();
            HandleEffects();

            if (animator != null)
            {
                animator.SetFloat("Speed", _isCrouching || _isKnockedBack ? 0f : Mathf.Abs(_moveInput.x));
                animator.SetBool("IsGrounded", _isGrounded);
                animator.SetBool("IsCrouching", _isCrouching);

                animator.SetBool("IsHolding", _isHolding);
            }
        }

        private void HandleEffects()
        {
            if (runParticleSystem == null) return;

            bool isRunning = _isGrounded && Mathf.Abs(_moveInput.x) > 0.05f && !_isKnockedBack && !IsCrouching && CanMove;

            if (isRunning)
            {
                if (!runParticleSystem.isPlaying)
                    runParticleSystem.Play();
            }
            else
            {
                if (runParticleSystem.isPlaying)
                    runParticleSystem.Stop();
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
                _groundMaskWarningShown = true;
            }

            Vector3 origin = transform.position + Vector3.up * (_controller.radius + 0.05f);
            bool sphereHit = Physics.SphereCast(origin, _controller.radius * 0.95f, Vector3.down,
                out _, _controller.radius + groundCheckDistance, effectiveMask, QueryTriggerInteraction.Ignore);

            bool wasGrounded = _isGrounded;

            _isGrounded = sphereHit || _controller.isGrounded;

            if (_isGrounded && !wasGrounded)
            {
                if (_hasJumped && RescueRangers.Audio.AudioManager.Instance != null)
                {
                    RescueRangers.Audio.AudioManager.Instance.PlayJump();
                }

                _hasJumped = false;
            }

            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;

                if (_controller.isGrounded && _velocity.y < 0f)
                {
                    _velocity.y = -2f;
                }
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
            if (!CanMove || _isKnockedBack)
            {
                float pushX = _isKnockedBack ? _velocity.x : 0f;
                Vector3 move = new Vector3(pushX, _velocity.y, 0f);

                _controller.Move(move * Time.deltaTime);
                EnforceZLock();
                return;
            }

            float control = _isGrounded ? 1f : airControlMultiplier;
            float horizontal = _isCrouching ? 0f : _moveInput.x * runSpeed * control;

            Vector3 normalMove = new Vector3(horizontal, _velocity.y, 0f);
            _controller.Move(normalMove * Time.deltaTime);
            EnforceZLock();
        }

        private void EnforceZLock()
        {
            if (lockZPosition && !Mathf.Approximately(transform.position.z, lockedZValue))
            {
                Vector3 pos = transform.position;
                pos.z = lockedZValue;
                transform.position = pos;
            }
        }

        private void HandleGravityAndJump()
        {
            if (_isKnockedBack)
            {
                _velocity.y += gravity * Time.deltaTime;
                return;
            }

            if (_velocity.y > 0f)
            {
                Vector3 headPos = transform.position + _controller.center + (Vector3.up * (_controller.height * 0.5f));
                float checkRadius = _controller.radius * 0.5f;

                if (Physics.CheckSphere(headPos + (Vector3.up * 0.1f), checkRadius, headBumpMask, QueryTriggerInteraction.Ignore))
                {
                    _velocity.y = -2f;
                    _jumpInProgress = false;
                }
            }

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

                _hasJumped = true;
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

        public void ApplyKnockback(Transform damageSource = null)
        {
            _isKnockedBack = true;
            _knockbackTimer = knockbackDuration;

            float dirX = 1f;
            if (damageSource != null)
            {
                dirX = transform.position.x > damageSource.position.x ? 1f : -1f;
            }
            else
            {
                dirX = _facingRight ? -1f : 1f;
            }

            _velocity.x = dirX * knockbackForce.x;
            _velocity.y = knockbackForce.y;

            _jumpInProgress = false;
            _isCrouching = false;
            _hasJumped = false;

            _controller.height = _standingHeight;
            _controller.center = _standingCenter;
        }

        public void SetHoldingState(bool isHolding)
        {
            _isHolding = isHolding;
        }

        public void TriggerPickUpAnimation()
        {
            if (animator != null) animator.SetTrigger("PickUp");
        }

        public void TriggerThrowAnimation()
        {
            if (animator != null) animator.SetTrigger("Throw");
        }

        public PlayerControls Controls => _controls ??= new PlayerControls();

        private void OnDrawGizmosSelected()
        {
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null)
            {
                Vector3 headPos = transform.position + cc.center + (Vector3.up * (cc.height * 0.5f));
                Vector3 checkPos = headPos + (Vector3.up * 0.1f);
                float checkRadius = cc.radius * 0.5f;

                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(checkPos, checkRadius);
            }
        }
    }
}
