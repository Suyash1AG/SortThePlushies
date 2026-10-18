using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    [Header("Input Asset")]
    [SerializeField] private InputActionAsset inputActions;

    // Movement & Look Events
    public event Action<Vector2> OnMoveInput;
    public event Action<Vector2> OnLookInput;
    public event Action<bool> OnSprintInput;
    public event Action<bool> OnCrouchInput;
    public event Action OnJumpPressed;

    // Interaction Events
    public event Action OnInteractPressed;
    public event Action OnThrowPressed;
    public event Action<float> OnCycleInventory;

    // Ability Events
    public event Action OnAbility1Pressed;
    public event Action OnAbility2Pressed;
    public event Action OnAbility3Pressed;
    public event Action OnAbility4Pressed;
    public event Action OnPausePressed;

    private InputAction IA_Move, IA_Look, IA_Sprint, IA_Crouch, IA_Jump;
    private InputAction IA_Interact, IA_Throw, IA_Cycle;
    private InputAction IA_Ability1, IA_Ability2, IA_Ability3, IA_Ability4, IA_Pause;

    // UI Actions
    private InputAction IA_UnPause;

    private void Awake()
    {
        // Player Map
        InputActionMap playerMap = inputActions.FindActionMap("Player");

        IA_Move = playerMap.FindAction("Move");
        IA_Look = playerMap.FindAction("Look");
        IA_Sprint = playerMap.FindAction("Sprint");
        IA_Crouch = playerMap.FindAction("Crouch");
        IA_Jump = playerMap.FindAction("Jump");

        IA_Interact = playerMap.FindAction("Interact");
        IA_Throw = playerMap.FindAction("Throw");
        IA_Cycle = playerMap.FindAction("Cycle");

        IA_Ability1 = playerMap.FindAction("Ability1");
        IA_Ability2 = playerMap.FindAction("Ability2");
        IA_Ability3 = playerMap.FindAction("Ability3");
        IA_Ability4 = playerMap.FindAction("Ability4");
        IA_Pause = playerMap.FindAction("Pause");

        // UI Map
        InputActionMap uiMap = inputActions.FindActionMap("UI");
        IA_UnPause = uiMap.FindAction("UnPause");
    }

    private void OnEnable() => inputActions.FindActionMap("Player").Enable();

    private void OnDisable()
    {
        inputActions.FindActionMap("Player").Disable();
        inputActions.FindActionMap("UI").Disable();
    }

    private void Update()
    {
        // Broadcast continuous values
        OnMoveInput?.Invoke(IA_Move.ReadValue<Vector2>());
        OnLookInput?.Invoke(IA_Look.ReadValue<Vector2>());

        // Broadcast button hold states
        OnSprintInput?.Invoke(IA_Sprint.IsPressed());
        OnCrouchInput?.Invoke(IA_Crouch.IsPressed());

        // Broadcast single-frame button presses
        if (IA_Jump.WasPressedThisFrame()) OnJumpPressed?.Invoke();
        if (IA_Interact.WasPressedThisFrame()) OnInteractPressed?.Invoke();
        if (IA_Throw.WasPressedThisFrame()) OnThrowPressed?.Invoke();

        if (IA_Cycle.WasPressedThisFrame())
        {
            float cycleInput = IA_Cycle.ReadValue<float>();
            OnCycleInventory?.Invoke(cycleInput);
        }

        if (IA_Ability1.WasPressedThisFrame()) OnAbility1Pressed?.Invoke();
        if (IA_Ability2.WasPressedThisFrame()) OnAbility2Pressed?.Invoke();
        if (IA_Ability3.WasPressedThisFrame()) OnAbility3Pressed?.Invoke();
        if (IA_Ability4.WasPressedThisFrame()) OnAbility4Pressed?.Invoke();

        // Handle Pausing
        bool pausePressed = IA_Pause != null && IA_Pause.WasPressedThisFrame();
        bool unpausePressed = IA_UnPause != null && IA_UnPause.WasPressedThisFrame();

        if (pausePressed || unpausePressed)
        {
            if (UpgradeUIManager.Instance != null && UpgradeUIManager.Instance.IsMenuOpen)
            {
                UpgradeUIManager.Instance.CloseMenu();
            }
            else if (BuffUIManager.Instance != null && BuffUIManager.Instance.IsMenuOpen)
            {
                BuffUIManager.Instance.CloseMenu();
            }
            else if (MusicManager.Instance != null && MusicManager.Instance.IsMenuOpen)
            {
                MusicManager.Instance.CloseMenu();
            }
            else if (Note.Instance != null && Note.Instance.isNoteOpen)
            {
                Note.Instance.CloseNote();
            }
            else
            {
                OnPausePressed?.Invoke();
            }
        }
    }

    public void EnableUIMode()
    {
        inputActions.FindActionMap("Player").Disable();
        inputActions.FindActionMap("UI").Enable();
    }

    public void EnablePlayerMode()
    {
        inputActions.FindActionMap("UI").Disable();
        inputActions.FindActionMap("Player").Enable();
    }
}