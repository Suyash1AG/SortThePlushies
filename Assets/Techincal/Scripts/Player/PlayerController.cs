using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform playerCamera;
    
    // Reference our new centralized Input Manager
    private InputManager input; 

    [Header("Settings")]
    [SerializeField] private Vector3 defaultCameraPosition = new Vector3(0, 0.8f, 0);
    [SerializeField] private Vector3 crouchedCameraPosition = new Vector3(0, 0.5f, 0);
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float sprintSpeed = 6f;
    [SerializeField] private float crouchSpeed = 1.5f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    private Vector2 lookInput;
    private Vector2 moveInput;

    private float cameraPitch;
    private float cameraYaw;
    private bool isSprinting, isCrouching, wasCrouching = false;
    
    // Variables to track the raw input state for the Toggle/Hold logic
    private bool sprintInputActive, crouchInputActive;
    private bool wasSprintInputActive, wasCrouchInputActive;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        input = GetComponent<InputManager>();
    }

    private void OnEnable()
    {
        // Subscribe to the Input Manager events
        input.OnMoveInput += val => moveInput = val;
        input.OnLookInput += val => lookInput = val;
        input.OnSprintInput += val => sprintInputActive = val;
        input.OnCrouchInput += val => crouchInputActive = val;
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks
        input.OnMoveInput -= val => moveInput = val;
        input.OnLookInput -= val => lookInput = val;
        input.OnSprintInput -= val => sprintInputActive = val;
        input.OnCrouchInput -= val => crouchInputActive = val;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        cameraYaw = playerCamera.eulerAngles.y;
        cameraPitch = playerCamera.eulerAngles.x;

        mouseSensitivity = PlayerPrefs.GetFloat("Sensitivity", mouseSensitivity);
    }

    private void Update()
    {
        HandleSprint();
        HandleCrouch();
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }

    private void LateUpdate()
    {
        HandleLook();
    }

    private void HandleLook()
    {
        cameraYaw += lookInput.x * mouseSensitivity;
        cameraPitch -= lookInput.y * mouseSensitivity;

        cameraPitch = Mathf.Clamp(cameraPitch, minPitch, maxPitch);
        playerCamera.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
    }

    private void HandleMovement()
    {
        Vector3 forward = playerCamera.forward;
        Vector3 right = playerCamera.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;
        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);

        Vector3 targetVelocity = moveDirection * currentSpeed;
        targetVelocity.y = rb.linearVelocity.y; // Preserve gravity

        rb.linearVelocity = targetVelocity;
    }

    private void HandleSprint()
    {
        if (!UpgradeManager.Instance.hasSprint) return;
        bool isHoldMode = PlayerPrefs.GetInt("IsSprintHold", 1) == 1;
        bool pressedThisFrame = sprintInputActive && !wasSprintInputActive;

        isSprinting = isHoldMode ? sprintInputActive : (pressedThisFrame ? !isSprinting : isSprinting);
        
        wasSprintInputActive = sprintInputActive;
    }

    private void HandleCrouch()
    {
        bool isHoldMode = PlayerPrefs.GetInt("IsCrouchHold", 1) == 1;
        bool pressedThisFrame = crouchInputActive && !wasCrouchInputActive;

        isCrouching = isHoldMode ? crouchInputActive : (pressedThisFrame ? !isCrouching : isCrouching);
        if (isSprinting && isCrouching) isSprinting = false;

        if (wasCrouching != isCrouching)
        {
            LeanTween.cancel(playerCamera.gameObject);
            if (isCrouching) LeanTween.moveLocal(playerCamera.gameObject, crouchedCameraPosition, 0.1f);
            else LeanTween.moveLocal(playerCamera.gameObject, defaultCameraPosition, 0.1f);
        }

        wasCrouching = isCrouching;
        wasCrouchInputActive = crouchInputActive;
    }

    public void UpdateSensitivity(float value) => mouseSensitivity = value;
}