using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform playerCameraTransfrom;
    [SerializeField] private Camera playerCamera;

    private InputManager input;

    [Header("Movement Settings")]
    [SerializeField] private Vector3 defaultCameraPosition = new Vector3(0, 0.8f, 0);
    [SerializeField] private Vector3 crouchedCameraPosition = new Vector3(0, 0.5f, 0);
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float sprintSpeed = 6f;
    [SerializeField] private float crouchSpeed = 1.5f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float playerHeight = 2f;

    [Header("FOV Settings")]
    [SerializeField] private float idleFOV = 60f;
    [SerializeField] private float walkFOV = 62f;
    [SerializeField] private float sprintFOV = 65f;
    [SerializeField] private float fovSmoothTime = 0.15f;

    [Header("Audio")]
    [SerializeField] private AudioSource playerAudioSource; // <-- Dedicated Source
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float baseStepInterval = 0.5f;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landClip;

    private Vector2 lookInput;
    private Vector2 moveInput;

    private float fovVelocity;
    private float cameraPitch;
    private float cameraYaw;
    private bool isSprinting, isCrouching, wasCrouching = false;
    private bool isGrounded, wasGrounded = true;

    private bool sprintInputActive, crouchInputActive;
    private bool wasSprintInputActive, wasCrouchInputActive;
    private float stepTimer;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        input = GetComponent<InputManager>();
    }

    private void OnEnable()
    {
        input.OnMoveInput += val => moveInput = val;
        input.OnLookInput += val => lookInput = val;
        input.OnSprintInput += val => sprintInputActive = val;
        input.OnCrouchInput += val => crouchInputActive = val;
        input.OnJumpPressed += HandleJump;
    }

    private void OnDisable()
    {
        input.OnMoveInput -= val => moveInput = val;
        input.OnLookInput -= val => lookInput = val;
        input.OnSprintInput -= val => sprintInputActive = val;
        input.OnCrouchInput -= val => crouchInputActive = val;
        input.OnJumpPressed -= HandleJump;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        cameraYaw = playerCameraTransfrom.eulerAngles.y;
        cameraPitch = playerCameraTransfrom.eulerAngles.x;

        mouseSensitivity = PlayerPrefs.GetFloat("Sensitivity", mouseSensitivity);
    }

    private void Update()
    {
        HandleGroundCheck();
        HandleSprint();
        HandleCrouch();
        HandleFootsteps();
        HandleFOV();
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
        cameraYaw += (lookInput.x * PlayerPrefs.GetInt("XInvert", 1)) * mouseSensitivity;
        cameraPitch -= (lookInput.y * PlayerPrefs.GetInt("YInvert", 1)) * mouseSensitivity;

        cameraPitch = Mathf.Clamp(cameraPitch, minPitch, maxPitch);
        playerCameraTransfrom.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
    }

    private void HandleMovement()
    {
        Vector3 forward = playerCameraTransfrom.forward;
        Vector3 right = playerCameraTransfrom.right;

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

    private void HandleGroundCheck()
    {
        float rayLength = (playerHeight * 0.5f) + 0.2f;
        isGrounded = Physics.Raycast(transform.position, Vector3.down, rayLength, groundLayer);

        if (isGrounded && !wasGrounded)
        {
            if (landClip != null && playerAudioSource != null)
            {
                playerAudioSource.pitch = Random.Range(0.9f, 1.1f);
                playerAudioSource.PlayOneShot(landClip, 0.9f);
            }
        }

        wasGrounded = isGrounded;
    }

    private void HandleJump()
    {
        if (isGrounded && !isCrouching)
        {
            // Zero out vertical velocity before jumping for consistent height
            Vector3 newLinearVelocity = Vector3.zero;
            newLinearVelocity.x = rb.linearVelocity.x;
            newLinearVelocity.z = rb.linearVelocity.z;
            rb.linearVelocity = newLinearVelocity;
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

            if (jumpClip != null && playerAudioSource != null)
            {
                playerAudioSource.pitch = Random.Range(0.9f, 1.1f);
                playerAudioSource.PlayOneShot(jumpClip, 0.8f);
            }
        }
    }

    private void HandleSprint()
    {
        if (UpgradeManager.Instance != null && !UpgradeManager.Instance.hasSprint) return;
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
            LeanTween.cancel(playerCameraTransfrom.gameObject);
            if (isCrouching) LeanTween.moveLocal(playerCameraTransfrom.gameObject, crouchedCameraPosition, 0.1f);
            else LeanTween.moveLocal(playerCameraTransfrom.gameObject, defaultCameraPosition, 0.1f);
        }

        wasCrouching = isCrouching;
        wasCrouchInputActive = crouchInputActive;
    }

    private void HandleFOV()
    {
        if (playerCamera == null) return;

        float targetFOV = idleFOV;

        // Check horizontal velocity to confirm the player is actually moving
        Vector3 horizontalVelocity = Vector3.zero;
        horizontalVelocity.x = rb.linearVelocity.x;
        horizontalVelocity.z = rb.linearVelocity.z;

        bool isMoving = horizontalVelocity.sqrMagnitude > 0.1f;

        if (isMoving)
        {
            targetFOV = isSprinting ? sprintFOV : walkFOV;
        }

        // Use SmoothDamp instead of Lerp for a natural, spring-like transition
        playerCamera.fieldOfView = Mathf.SmoothDamp(
            playerCamera.fieldOfView,
            targetFOV,
            ref fovVelocity,
            fovSmoothTime
        );
    }

    private void HandleFootsteps()
    {
        // Strip out the Y velocity so jumping/falling doesn't trigger footsteps
        Vector3 horizontalVelocity = Vector3.zero;
        horizontalVelocity.x = rb.linearVelocity.x;
        horizontalVelocity.z = rb.linearVelocity.z;

        if (isGrounded && horizontalVelocity.sqrMagnitude > 0.2f)
        {
            stepTimer -= Time.deltaTime;

            if (stepTimer <= 0f)
            {
                PlayFootstep();

                float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);
                float speedMultiplier = walkSpeed / currentSpeed;

                stepTimer = baseStepInterval * speedMultiplier;
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0 || playerAudioSource == null) return;

        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];

        playerAudioSource.pitch = Random.Range(0.9f, 1.1f);
        float volume = isCrouching ? 0.4f : 0.8f;

        playerAudioSource.PlayOneShot(clip, volume);
    }

    public void UpdateSensitivity(float value) => mouseSensitivity = value;

    public void ApplyEnergyDrink(float duration) => StartCoroutine(EnergyDrinkRoutine(duration));

    private System.Collections.IEnumerator EnergyDrinkRoutine(float duration)
    {
        float oldWalk = walkSpeed;
        float oldSprint = sprintSpeed;
        float oldJump = jumpForce;
        walkSpeed *= 2f;
        sprintSpeed *= 2f;
        jumpForce *= 2f;

        yield return new WaitForSeconds(duration);

        walkSpeed = oldWalk;
        sprintSpeed = oldSprint;
        jumpForce = oldJump;
    }
}