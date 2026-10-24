using UnityEngine;
using UnityEngine.EventSystems;

public class UIFocusRestorer : MonoBehaviour
{
    [Tooltip("The UI buttons to select when the controller regains focus.")]
    [Header("Default Canvas")]
    [SerializeField] private GameObject defaultSelectedButton, defaultCanvas;

    [Header("Music Canvas")]
    [SerializeField] private GameObject musicSelectedButton, musicCanvas;

    [Header("Upgrade Canvas")]
    [SerializeField] private GameObject upgradeSelectedButton, upgradeCanvas;

    [Header("Buff Canvas")]
    [SerializeField] private GameObject buffSelectedButton, buffCanvas;

    private void Start()
    {
        // Subscribe to the event from your tracker
        if (InputDeviceTracker.Instance != null) InputDeviceTracker.Instance.OnDeviceChanged += HandleDeviceChanged;
        if (UpgradeUIManager.Instance != null) UpgradeUIManager.Instance.OnMenuOpen += SetFocus;
        if (MusicManager.Instance != null) MusicManager.Instance.OnMenuOpen += SetFocus;
        if (BuffUIManager.Instance != null) BuffUIManager.Instance.OnMenuOpen += SetFocus;
        if (GameManager.Instance != null) GameManager.Instance.OnPauseStateChanged += OnPause;
    }

    private void OnDestroy()
    {
        // Always unsubscribe to prevent memory leaks
        if (InputDeviceTracker.Instance != null) InputDeviceTracker.Instance.OnDeviceChanged -= HandleDeviceChanged;
        if (UpgradeUIManager.Instance != null) UpgradeUIManager.Instance.OnMenuOpen -= SetFocus;
        if (MusicManager.Instance != null) MusicManager.Instance.OnMenuOpen -= SetFocus;
        if (BuffUIManager.Instance != null) BuffUIManager.Instance.OnMenuOpen -= SetFocus;
        if (GameManager.Instance != null) GameManager.Instance.OnPauseStateChanged -= OnPause;
    }

    private void HandleDeviceChanged(DeviceFamily newDevice)
    {
        // If the player switches back to a gamepad (Xbox or PlayStation)
        if (newDevice == DeviceFamily.Xbox || newDevice == DeviceFamily.PlayStation)
        {
            // Check if the EventSystem has lost focus (current selected is null)
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                // Force the EventSystem to clear and select your default button
                SetFocus();
            }
        }
    }

    private void OnPause(bool state) => SetFocus();

    private void SetFocus()
    {
        EventSystem.current.SetSelectedGameObject(null);

        if (defaultSelectedButton != null && defaultCanvas.activeSelf)
        {
            EventSystem.current.SetSelectedGameObject(defaultSelectedButton);
        }
        else if (musicSelectedButton != null && musicCanvas.activeSelf)
        {
            EventSystem.current.SetSelectedGameObject(musicSelectedButton);
        }
        else if (upgradeSelectedButton != null && upgradeCanvas.activeSelf)
        {
            EventSystem.current.SetSelectedGameObject(upgradeSelectedButton);
        }
        else if (buffSelectedButton != null && buffCanvas.activeSelf)
        {
            EventSystem.current.SetSelectedGameObject(buffSelectedButton);
        }
    }
}