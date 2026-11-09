using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
using System;

public enum DeviceFamily { KeyboardMouse, Xbox, PlayStation }

public class InputDeviceTracker : MonoBehaviour
{
    public static InputDeviceTracker Instance { get; private set; }

    public DeviceFamily CurrentDevice { get; private set; } = DeviceFamily.KeyboardMouse;
    public event Action<DeviceFamily> OnDeviceChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(Instance.gameObject);
            Instance = this;
        }
    }

    private void OnEnable()
    {
        InputSystem.onActionChange += HandleActionChange;
    }

    private void OnDisable()
    {
        InputSystem.onActionChange -= HandleActionChange;
    }

    private void HandleActionChange(object obj, InputActionChange change)
    {
        // Only check when a button/axis is actively used
        if (change == InputActionChange.ActionPerformed)
        {
            InputAction action = (InputAction)obj;
            InputDevice device = action.activeControl.device;

            DeviceFamily newDevice = CurrentDevice;

            // Determine the specific hardware family
            if (device is Keyboard || device is Mouse)
            {
                newDevice = DeviceFamily.KeyboardMouse;
            }
            else if (device is DualShockGamepad) // Covers PS4 & PS5 DualSense
            {
                newDevice = DeviceFamily.PlayStation;
            }
            else if (device is XInputController || device is Gamepad) // Default to Xbox for PC gamepads
            {
                newDevice = DeviceFamily.Xbox;
            }

            // Only fire the event if the player actually switched devices
            if (newDevice != CurrentDevice)
            {
                CurrentDevice = newDevice;
                OnDeviceChanged?.Invoke(CurrentDevice);
                Debug.Log($"Input swapped to: {CurrentDevice}");
            }
        }
    }
}