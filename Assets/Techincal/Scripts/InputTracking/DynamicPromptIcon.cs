using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class DynamicPromptIcon : MonoBehaviour
{
    [Header("Device Icons")]
    public Sprite keyboardIcon; // E.g., Left Click Mouse icon
    public Sprite playstationIcon; // E.g., R1 button
    public Sprite xboxIcon;     // E.g., RB button

    private Image promptImage;

    private void Awake()
    {
        promptImage = GetComponent<Image>();
    }

    private void Start()
    {
        if (InputDeviceTracker.Instance != null)
        {
            InputDeviceTracker.Instance.OnDeviceChanged += UpdateIcon;

            // Set the initial icon on boot
            UpdateIcon(InputDeviceTracker.Instance.CurrentDevice);
        }
    }

    private void OnDestroy()
    {
        if (InputDeviceTracker.Instance != null)
        {
            InputDeviceTracker.Instance.OnDeviceChanged -= UpdateIcon;
        }
    }

    private void UpdateIcon(DeviceFamily activeDevice)
    {
        switch (activeDevice)
        {
            case DeviceFamily.KeyboardMouse:
                promptImage.sprite = keyboardIcon;
                break;
            case DeviceFamily.Xbox:
                promptImage.sprite = xboxIcon;
                break;
            case DeviceFamily.PlayStation:
                promptImage.sprite = playstationIcon;
                break;
        }
    }
}