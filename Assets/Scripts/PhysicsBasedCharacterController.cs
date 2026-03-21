using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class PhysicsBasedCharacterController : MonoBehaviour
{
    [Header("PlayerSize")]
    private float rideHeight;
    private float rayLength;
    public float rayBuffer = 0.1f;
    public float playerHeight = 1.7f;

    public float groundClearance = 0.3f;
    private float capsuleHeight;
    public float rideSpringStrength = 500f;
    public float rideSpringDamping = 20f;

    [Header("Movement")]
    private float maxSpeed;
    public float acceleration = 5f;
    public float sprintSpeed = 8f;
    public float walkSpeed = 2f;

    [Header("Jumping")]
    public float jumpForce = 6f;
    public float jumpCooldown = 0.2f;
    public float airMultiplier = 0.5f;
    public float coyoteTime = 0.1f;
    private float coyoteTimeCounter;
    private bool jumpKeyReleased = false;

    public float downwardJumpCutForce = 0f;
    bool readyToJump;
    bool isJumping;

    [Header("Crouching")]
    public float crouchSpeed = 10f;
    public float crouchMaxSpeed = 2f;
    public float crouchYScale = 0.5f;
    private float originalYScale;
    private bool isCrouching;
    private float targetScaleY;

    [Header("Input")]
    public InputActionReference moveAction;
    public InputActionReference jumpAction;
    public InputActionReference sprintAction;
    public InputActionReference crouchAction;

    [Header("Ground Check")]
    public LayerMask whatIsGround;
    public bool grounded;

    [Header("Slope Handling")]
    public float maxSlopeAngle = 45f;
    public float slopeSlideMultiplier = 1f;
    private bool onSlope;

    [Header("Components")]
    public TextMeshProUGUI speedText;

    public Transform cameraPos;
    float horizontalInput;
    float verticalInput;
    Vector3 moveInput;
    Rigidbody rb;
    CapsuleCollider capsuleCol;
    Transform cameraTransform;

    public bool hideMouse = true;

    public MovementState state;
    public enum MovementState
    {
        walking,
        sprinting,
        crouching,
        air
    }

    private void OnEnable()
    {
        if (moveAction != null && moveAction.action != null) moveAction.action.Enable();
        if (jumpAction != null && jumpAction.action != null)
        {
            jumpAction.action.Enable();
            jumpAction.action.performed += OnJumpPerformed;
            jumpAction.action.canceled += OnJumpCanceled;
        }
        if (sprintAction != null && sprintAction.action != null) sprintAction.action.Enable();
        if (crouchAction != null && crouchAction.action != null) crouchAction.action.Enable();
    }

    private void OnDisable()
    {
        if (jumpAction != null && jumpAction.action != null)
        {
            jumpAction.action.performed -= OnJumpPerformed;
            jumpAction.action.canceled -= OnJumpCanceled;
            jumpAction.action.Disable();
        }
        if (moveAction != null && moveAction.action != null) moveAction.action.Disable();
        if (sprintAction != null && sprintAction.action != null) sprintAction.action.Disable();
        if (crouchAction != null && crouchAction.action != null) crouchAction.action.Disable();
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCol = GetComponent<CapsuleCollider>();
        rb.freezeRotation = true;
        readyToJump = true;
        jumpKeyReleased = false;
        originalYScale = transform.localScale.y;

        cameraTransform = Camera.main.transform;

        if (hideMouse)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        capsuleHeight = playerHeight - (playerHeight * groundClearance);
        rideHeight = (playerHeight * groundClearance) + (capsuleHeight * 0.5f);
        rayLength = rideHeight + (playerHeight * groundClearance * rayBuffer);

        capsuleCol.height = capsuleHeight;
        capsuleCol.radius = playerHeight / 9f;
        cameraPos.localPosition = new Vector3(0, (capsuleHeight * 0.5f) - capsuleCol.radius, 0);
    }

    private void Update()
    {
        GetInput();
        StateHandler();

        float targetScale = isCrouching ? crouchYScale : originalYScale;
        if (CanStandUp() || transform.localScale.y > targetScale)
            transform.localScale = new Vector3(transform.localScale.x, Mathf.Lerp(transform.localScale.y, targetScale, crouchSpeed * Time.deltaTime), transform.localScale.z);
    }

    private bool CanStandUp()
    {
        Vector3 rayOrigin = transform.position;
        float standUpHeight = (capsuleHeight * 0.5f * transform.localScale.y) + 0.1f;
        return !Physics.Raycast(rayOrigin, Vector3.up, standUpHeight, whatIsGround);
    }

    private void FixedUpdate()
    {
        Float();
        MovePlayer();
        ApplyDownwardJumpCut();
    }

    private void GetInput()
    {
        Vector2 moveVec = Vector2.zero;
        if (moveAction != null && moveAction.action != null) moveVec = moveAction.action.ReadValue<Vector2>();
        horizontalInput = moveVec.x;
        verticalInput = moveVec.y;

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;
        cameraForward.y = 0;
        cameraRight.y = 0;
        cameraForward.Normalize();
        cameraRight.Normalize();

        moveInput = cameraForward * verticalInput + cameraRight * horizontalInput;

        float crouchVal = 0f;
        if (crouchAction != null && crouchAction.action != null) crouchVal = crouchAction.action.ReadValue<float>();

        if (crouchVal > 0.5f)
        {
            targetScaleY = crouchYScale;
            isCrouching = true;
        }
        else
        {
            targetScaleY = originalYScale;
            isCrouching = false;
        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if (grounded && readyToJump)
        {
            Jump();
        }
    }

    private void OnJumpCanceled(InputAction.CallbackContext ctx)
    {
        if (isJumping)
        {
            jumpKeyReleased = true;
        }
    }

    private void Float()
    {
        RaycastHit hit;
        Vector3 vel = rb.linearVelocity;
        Vector3 rayDir = Vector3.down;

        if (Physics.Raycast(transform.position, rayDir, out hit, rayLength * transform.localScale.y, whatIsGround))
        {
            Vector3 normal = hit.normal;
            float slopeAngle = Vector3.Angle(normal, Vector3.up);

            if (slopeAngle > maxSlopeAngle && !isJumping)
            {
                grounded = false;
                Vector3 slopeForce = Vector3.ProjectOnPlane(Vector3.down, normal).normalized * slopeSlideMultiplier;
                rb.AddForce(slopeForce, ForceMode.Acceleration);
            }
            else if (!isJumping)
            {
                grounded = true;
                float x = hit.distance - rideHeight * transform.localScale.y;
                float relVel = Vector3.Dot(rayDir, vel);
                float force = (x * rideSpringStrength) - (relVel * rideSpringDamping);
                rb.AddForce(rayDir * force, ForceMode.Acceleration);
            }

            if (isJumping && readyToJump && hit.distance - rideHeight * transform.localScale.y > 0)
            {
                isJumping = false;
            }
        }
        else
        {
            grounded = false;
        }
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        readyToJump = false;
        isJumping = true;
        Invoke(nameof(ResetJump), jumpCooldown);
    }

    private void ResetJump()
    {
        readyToJump = true;
    }

    private void ApplyDownwardJumpCut()
    {
        if (isJumping)
        {
            if (jumpKeyReleased || rb.linearVelocity.y < 0f)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y / 2f, rb.linearVelocity.z);
                rb.AddForce(Vector3.down * downwardJumpCutForce, ForceMode.Impulse);
                isJumping = false;
                jumpKeyReleased = false;
            }
        }
    }

    private void MovePlayer()
    {
        Vector3 goalVelocity = moveInput * maxSpeed;
        Vector3 currentFlatVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        Vector3 moveForce = (goalVelocity - currentFlatVelocity) * acceleration;

        if (!grounded) moveForce *= airMultiplier;
        rb.AddForce(moveForce, ForceMode.Force);
    }

    private void StateHandler()
    {
        float sprintVal = 0f;
        float crouchVal = 0f;

        if (sprintAction != null && sprintAction.action != null) sprintVal = sprintAction.action.ReadValue<float>();
        if (crouchAction != null && crouchAction.action != null) crouchVal = crouchAction.action.ReadValue<float>();

        if (grounded && sprintVal > 0.5f)
        {
            state = MovementState.sprinting;
            maxSpeed = sprintSpeed;
        }
        else if (grounded && crouchVal > 0.5f)
        {
            state = MovementState.crouching;
            maxSpeed = crouchMaxSpeed;
        }
        else if (grounded)
        {
            state = MovementState.walking;
            maxSpeed = walkSpeed;
        }
        else
        {
            state = MovementState.air;
        }
    }
}
