using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraPivot = null;
    [SerializeField] private InputActionReference move = null;
    [SerializeField] private InputActionReference look = null;
    [SerializeField] private InputActionReference sprint = null;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float walkingSpeed = 4f;
    [SerializeField, Min(0f)] private float sprintingSpeed = 6.5f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Mouse Look")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
    [SerializeField, Range(0f, 89f)] private float maxVerticalLookAngle = 85f;

    private Transform playerTransform;
    private Transform lookPivot;
    private CharacterController characterController;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction sprintAction;
    private bool movementInputEnabled = true;
    private bool cameraInputEnabled = true;
    private bool ownsCursorLock;
    private int cursorChangedFrame = -1;
    private float pitch;
    private float verticalSpeed;
    private Camera viewCamera;
    private float defaultFieldOfView;
    private float lookSensitivity;

    public bool MovementInputEnabled => movementInputEnabled;
    public bool CameraInputEnabled => cameraInputEnabled;
    public bool CursorChangedThisFrame => cursorChangedFrame == Time.frameCount;

    public void SetCursorCaptured(bool captured)
    {
        cursorChangedFrame = Time.frameCount;
        if (captured)
            CaptureCursor();
        else
        {
            ownsCursorLock = true;
            ReleaseCursor();
        }
    }

    private void Awake()
    {
        playerTransform = transform;
        characterController = GetComponent<CharacterController>();
        viewCamera = cameraPivot != null ? cameraPivot.GetComponent<Camera>() : null;
        if (viewCamera != null)
            defaultFieldOfView = viewCamera.fieldOfView;
    }

    private void OnEnable()
    {
        if (characterController == null)
        {
            Debug.LogWarning("PlayerController requires a CharacterController.", this);
            enabled = false;
            return;
        }

        if (cameraPivot == null || cameraPivot == playerTransform || !cameraPivot.IsChildOf(playerTransform))
        {
            Debug.LogWarning("Assign a child Transform to the PlayerController Camera Pivot field.", this);
            lookPivot = null;
        }
        else
        {
            lookPivot = cameraPivot;
            pitch = Mathf.DeltaAngle(0f, lookPivot.localEulerAngles.x);
        }

        verticalSpeed = 0f;
        moveAction = CreateAction(move, "Move");
        lookAction = CreateAction(look, "Look");
        sprintAction = CreateAction(sprint, "Sprint");
        SettingsManager.ControlsChanged += ApplyViewSettings;
        ApplyViewSettings();

        if (Application.isFocused && cameraInputEnabled)
            CaptureCursor();
    }

    private void OnDisable()
    {
        SettingsManager.ControlsChanged -= ApplyViewSettings;
        ReleaseAction(ref moveAction);
        ReleaseAction(ref lookAction);
        ReleaseAction(ref sprintAction);
        ReleaseCursor();
    }

    private void Update()
    {
        bool acceptsInput = UpdateCursor();

        if (acceptsInput && cameraInputEnabled)
            UpdateLook();

        if (characterController != null && characterController.enabled)
            UpdateMovement(acceptsInput && movementInputEnabled);
    }

    public void SetMovementInputEnabled(bool isEnabled)
    {
        movementInputEnabled = isEnabled;
    }

    public void SetCameraInputEnabled(bool isEnabled)
    {
        cameraInputEnabled = isEnabled;
    }

    private void UpdateLook()
    {
        if (lookPivot == null || lookAction?.activeControl?.device is not Mouse)
            return;

        // Pointer delta is displacement accumulated by the Input System this frame.
        Vector2 lookDelta = lookAction.ReadValue<Vector2>() * lookSensitivity;
        playerTransform.Rotate(Vector3.up, lookDelta.x, Space.World);
        pitch = Mathf.Clamp(pitch - lookDelta.y, -maxVerticalLookAngle, maxVerticalLookAngle);
        lookPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void UpdateMovement(bool acceptsMovementInput)
    {
        Vector3 velocity = Vector3.zero;
        if (acceptsMovementInput && moveAction != null)
        {
            Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            float speed = sprintAction?.IsPressed() == true ? sprintingSpeed : walkingSpeed;
            velocity = (playerTransform.right * input.x + playerTransform.forward * input.y) * speed;
        }

        // Keep resolving gravity even while the cursor is free or movement input is disabled.
        if (characterController.isGrounded && verticalSpeed < 0f)
            verticalSpeed = 0f;

        float deltaTime = Time.deltaTime;
        verticalSpeed += gravity * deltaTime;
        velocity.y = verticalSpeed;
        characterController.Move(velocity * deltaTime);
    }

    private bool UpdateCursor()
    {
        if (!Application.isFocused)
            return false;

        if (CursorChangedThisFrame)
            return false;

        if (Cursor.lockState == CursorLockMode.Locked)
            return true;

        if (cameraInputEnabled && Mouse.current?.leftButton.wasPressedThisFrame == true)
            CaptureCursor();

        return false;
    }

    private void ApplyViewSettings()
    {
        lookSensitivity = mouseSensitivity * SettingsManager.MouseMultiplier;
        if (viewCamera != null)
            viewCamera.fieldOfView = SettingsManager.FieldOfView ?? defaultFieldOfView;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            ReleaseCursor();
    }

    private void CaptureCursor()
    {
        cursorChangedFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ownsCursorLock = true;
    }

    private void ReleaseCursor()
    {
        if (!ownsCursorLock)
            return;

        cursorChangedFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ownsCursorLock = false;
    }

    private InputAction CreateAction(InputActionReference reference, string fieldName)
    {
        InputAction source = reference != null ? reference.action : null;
        if (source == null)
        {
            Debug.LogWarning($"Assign the PlayerController {fieldName} input action.", this);
            return null;
        }

        // Own the action's lifetime without disabling the asset's shared actions.
        InputAction action = source.Clone();
        action.Enable();
        return action;
    }

    private static void ReleaseAction(ref InputAction action)
    {
        action?.Disable();
        action?.Dispose();
        action = null;
    }
}
