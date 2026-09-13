using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform playerCamera;
    [SerializeField] private InputActionAsset inputActions;

    [Header("Settings")]
    [SerializeField] private Vector3 defaultCameraPosition = new Vector3(0, 0.8f, 0);
    [SerializeField] private Vector3 crouchedCameraPosition = new Vector3(0, 0.5f, 0);
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    private InputAction IA_Look, IA_Walk, IA_Sprint, IA_Crouch;
    private InputAction IA_Interact, IA_Throw, IA_Cycle;
    private InputAction IA_Ability1, IA_Ability2, IA_Ability3;
    private InputAction IA_Pause;

    private Vector2 lookInput;
    private Vector2 moveInput;

    private float cameraPitch;
    private float cameraYaw;
    private bool isSprinting, isCrouching, wasCrouching = false;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();

        InputActionMap playerMap = inputActions.FindActionMap("Player");
        IA_Look = playerMap.FindAction("Look");
        IA_Walk = playerMap.FindAction("Move");
        IA_Sprint = playerMap.FindAction("Sprint");
        IA_Crouch = playerMap.FindAction("Crouch");
        IA_Interact = playerMap.FindAction("Interact");
        IA_Throw = playerMap.FindAction("Throw");
        IA_Cycle = playerMap.FindAction("Cycle");
        IA_Ability1 = playerMap.FindAction("Ability1");
        IA_Ability2 = playerMap.FindAction("Ability2");
        IA_Ability3 = playerMap.FindAction("Ability3");
        IA_Pause = playerMap.FindAction("Pause");
    }

    private void OnEnable() => inputActions.FindActionMap("Player").Enable();
    private void OnDisable() => inputActions.FindActionMap("Player").Disable();

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        cameraYaw = playerCamera.eulerAngles.y;
        cameraPitch = playerCamera.eulerAngles.x;
    }

    private void Update()
    {
        lookInput = IA_Look.ReadValue<Vector2>();
        moveInput = IA_Walk.ReadValue<Vector2>();

        HandleSprint();
        HandleCrouch();
        HandleInteractions();
        HandleAbilities();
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
        // Calculate direction based on camera
        Vector3 forward = playerCamera.forward;
        Vector3 right = playerCamera.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;
        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);

        Vector3 targetVelocity = moveDirection * currentSpeed;
        targetVelocity.y = rb.linearVelocity.y;

        rb.linearVelocity = targetVelocity;
    }

    private void HandleSprint()
    {
        bool isHoldMode = PlayerPrefs.GetInt("IsSprintHold", 1) == 1;
        isSprinting = isHoldMode ? IA_Sprint.IsPressed() : (IA_Sprint.WasPressedThisFrame() ? !isSprinting : isSprinting);
    }
    private void HandleCrouch()
    {
        bool isHoldMode = PlayerPrefs.GetInt("IsCrouchHold", 1) == 1;
        isCrouching = isHoldMode ? IA_Crouch.IsPressed() : (IA_Crouch.WasPressedThisFrame() ? !isCrouching : isCrouching);

        if (wasCrouching != isCrouching)
        {
            LeanTween.cancel(playerCamera.gameObject);
            if (isCrouching) LeanTween.moveLocal(playerCamera.gameObject, crouchedCameraPosition, 0.1f);
            else LeanTween.moveLocal(playerCamera.gameObject, defaultCameraPosition, 0.1f);
        }

        wasCrouching = isCrouching;
    }

    private void HandleInteractions()
    {
        if(IA_Interact.WasPressedThisFrame())
        {

        }

        if (IA_Throw.WasPressedThisFrame())
        {

        }

        float cycleInput = IA_Cycle.ReadValue<float>(); // Might want to do: it can sometimes result in big values so just get dir by checking if < 0 or > 0
    }

    private void HandleAbilities()
    {
        if (IA_Ability1.WasPressedThisFrame())
        {

        }

        if (IA_Ability2.WasPressedThisFrame())
        {

        }

        if (IA_Ability3.WasPressedThisFrame())
        {

        }
    }

    private void TogglePause()
    {
        InputActionMap playerMap = inputActions.FindActionMap("Player");
        InputActionMap uiMap = inputActions.FindActionMap("UI");

        if (playerMap.enabled)

        {
            playerMap.Disable();
            uiMap.Enable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            uiMap.Disable();
            playerMap.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}