using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 6f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float airControlMultiplier = 0.6f;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float groundCheckDistance = 0.25f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator animator;

    private CharacterController _controller;
    private PlayerControls _controls;

    private Vector2 _moveInput;
    private Vector3 _velocity;
    private bool _isGrounded;
    private bool _jumpPressed;

    public bool CanMove { get; set; } = true;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _controls = new PlayerControls();

        if (cameraTransform == null && UnityEngine.Camera.main != null)
            cameraTransform = UnityEngine.Camera.main.transform;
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
        if (_isGrounded) _jumpPressed = true;
    }

    private void Update()
    {
        GroundCheck();
        HandleMovement();
        HandleGravityAndJump();

        if (animator != null)
        {
            animator.SetFloat("Speed", new Vector2(_moveInput.x, _moveInput.y).magnitude);
            animator.SetBool("IsGrounded", _isGrounded);
        }
    }

    private void GroundCheck()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        _isGrounded = Physics.SphereCast(origin, _controller.radius * 0.9f, Vector3.down,
            out _, groundCheckDistance + 0.1f, groundMask, QueryTriggerInteraction.Ignore);

        if (_isGrounded && _velocity.y < 0f)
            _velocity.y = -2f;
    }

    private void HandleMovement()
    {
        if (!CanMove)
        {
            _controller.Move(Vector3.zero);
            return;
        }

        Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
        camForward.y = 0f; camRight.y = 0f;
        camForward.Normalize(); camRight.Normalize();

        Vector3 moveDir = camForward * _moveInput.y + camRight * _moveInput.x;
        float control = _isGrounded ? 1f : airControlMultiplier;

        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        Vector3 horizontalMove = moveDir * walkSpeed * control;
        _controller.Move((horizontalMove + Vector3.up * _velocity.y) * Time.deltaTime);
    }

    private void HandleGravityAndJump()
    {
        if (_jumpPressed && _isGrounded)
        {
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            animator?.SetTrigger("Jump");
        }
        _jumpPressed = false;

        _velocity.y += gravity * Time.deltaTime;
    }

    public PlayerControls Controls => _controls;
}
