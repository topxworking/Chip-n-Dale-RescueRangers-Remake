using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float crouchMoveSpeed = 2.5f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 2f;

    [SerializeField] private float fallMultiplier = 2.5f;
    [SerializeField] private float lowJumpMultiplier = 2f;

    [Header("Crouch")]
    [SerializeField] private float standingHeight = 2f;
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchTransitionSpeed = 10f;

    private CharacterController controller;
    private PlayerControls controls;

    private Vector2 moveInput;
    private bool jumpPressed;
    private bool jumpHeld;
    private bool isCrouching;

    private Vector3 velocity;
    private Vector3 motion;
    private bool isGrounded;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        controls = new PlayerControls();

        controls.Player.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        controls.Player.Move.canceled += ctx => moveInput = Vector2.zero;

        controls.Player.Jump.performed += ctx => { jumpPressed = true; jumpHeld = true; };
        controls.Player.Jump.canceled += ctx => jumpHeld = false;

        controls.Player.Crouch.performed += ctx => isCrouching = true;
        controls.Player.Crouch.canceled += ctx => isCrouching = false;
    }

    private void OnEnable() => controls.Enable();
    private void OnDisable() => controls.Disable();

    private void Update()
    {
        GroundCheck();

        CalculateMove();
        HandleCrouch();
        CalculateJumpAndGravity();

        Vector3 finalMovement = motion + velocity;
        controller.Move(finalMovement * Time.deltaTime);

        jumpPressed = false;
    }

    private void GroundCheck()
    {
        isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
    }

    private void CalculateMove()
    {
        float horizontal = moveInput.x;
        float currentSpeed = isCrouching ? crouchMoveSpeed : moveSpeed;

        motion = new Vector3(horizontal, 0f, 0f) * currentSpeed;

        if (Mathf.Abs(horizontal) > 0.01f)
        {
            float targetAngle = horizontal > 0 ? 0f : 180f;
            transform.rotation = Quaternion.Euler(0f, targetAngle, 0f);
        }
    }

    private void CalculateJumpAndGravity()
    {
        if (jumpPressed && isGrounded && !isCrouching)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        float currentGravity = gravity;

        if (velocity.y < 0)
        {
            currentGravity = gravity * fallMultiplier;
        }
        else if (velocity.y > 0 && !jumpHeld)
        {
            currentGravity = gravity * lowJumpMultiplier;
        }

        velocity.y += currentGravity * Time.deltaTime;
    }

    private void HandleCrouch()
    {
        float targetHeight = isCrouching ? crouchHeight : standingHeight;

        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

        Vector3 center = controller.center;
        center.y = controller.height / 2f;
        controller.center = center;
    }
}