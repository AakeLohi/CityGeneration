using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Camera that follows a target transform for position and applies look input like a Cinemachine vcam:
/// - followTarget: camera world position follows this transform (reads transform.position so Rigidbody interpolation is respected)
/// - yawTarget: receives yaw (Y) rotation so player root rotates independently of camera pitch
/// - camera pitch (X) is applied to this camera and composed with yawTarget rotation
/// </summary>
public class CameraLook : MonoBehaviour
{
    [Header("Targets")]
    [Tooltip("World position follow target. Camera will follow this transform's position.")]
    public Transform followTarget;
    [Tooltip("Target that receives yaw rotation (Y axis). Can be the player root. If null yaw is applied to camera directly.")]
    public Transform yawTarget;

    [Header("Input & Look")]
    public float sensitivity = 0.15f;
    [Tooltip("Smooth time for input. Lower = snappier.")]
    public float lookSmoothing = 0.04f;
    public bool invertY = false;

    [Header("Follow")]
    [Tooltip("If true, camera will follow followTarget.position each frame.")]
    public bool followPosition = true;
    [Tooltip("If true camera will smooth position follow. Snap to target avoids perceived lag with physics objects.")]
    public bool smoothFollow = false;
    [Tooltip("Smoothing time used by SmoothDamp when smoothFollow is true.")]
    public float followSmoothTime = 0.03f;

    [Header("Cursor")]
    public bool lockCursor = true;

    // Input action
    private InputAction lookAction;

    // Look smoothing state
    private Vector2 smoothVelocity;
    private Vector2 currentLook;

    // Follow smoothing state
    private Vector3 followVelocity;
    private Vector3 followOffset;

    // rotation state
    private float yaw;
    private float pitch;

    void OnEnable()
    {
        lookAction = new InputAction("Look", InputActionType.Value);
        lookAction.AddBinding("<Mouse>/delta");
        lookAction.AddBinding("<Gamepad>/rightStick");
        lookAction.Enable();

        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void OnDisable()
    {
        if (lookAction != null)
        {
            lookAction.Disable();
            lookAction.Dispose();
            lookAction = null;
        }
    }

    void Start()
    {
        // Initialize rotations and follow offset so first frame is stable
        if (yawTarget != null)
            yaw = yawTarget.eulerAngles.y;
        else
            yaw = transform.eulerAngles.y;

        pitch = transform.eulerAngles.x;

        if (followTarget != null)
            followOffset = transform.position - followTarget.position;
        else
            followOffset = Vector3.zero;
    }

    void Update()
    {
        if (lookAction == null) return;

        Vector2 raw = lookAction.ReadValue<Vector2>();
        raw *= sensitivity;
        if (invertY) raw.y = -raw.y;

        currentLook = Vector2.SmoothDamp(currentLook, raw, ref smoothVelocity, lookSmoothing);

        yaw += currentLook.x;
        pitch -= currentLook.y;
        pitch = Mathf.Clamp(pitch, -89f, 89f);
    }

    void LateUpdate()
    {
        // Follow position first so camera world position updates with target
        if (followPosition && followTarget != null)
        {
            Vector3 targetPos = followTarget.position + followOffset;
            if (smoothFollow)
            {
                transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref followVelocity, followSmoothTime);
            }
            else
            {
                transform.position = targetPos;
            }
        }

        // Apply yaw to yawTarget, then apply camera pitch and compose with yaw so camera faces correctly
        if (yawTarget != null)
        {
            yawTarget.rotation = Quaternion.Euler(0f, yaw, 0f);

            // camera rotation = yawTarget.rotation * pitchRotation
            Quaternion pitchRot = Quaternion.Euler(pitch, 0f, 0f);
            transform.rotation = yawTarget.rotation * pitchRot;
        }
        else
        {
            // no yaw target: apply yaw and pitch directly to camera
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }

    /// <summary>
    /// Toggle cursor lock at runtime.
    /// </summary>
    public void SetCursorLocked(bool locked)
    {
        lockCursor = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
