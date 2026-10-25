using UnityEngine;
using UnityEngine.Localization.Settings;

public class VendingMachine : MonoBehaviour, IInteractable
{
    [SerializeField] private MeshRenderer machineRenderer;

    private int originalLayer;
    private int hoverLayer;

    private void Start()
    {
        if (machineRenderer != null) originalLayer = machineRenderer.gameObject.layer;
        hoverLayer = LayerMask.NameToLayer("HoverOutlinedInteractable");
    }

    public void Interact()
    {
        BuffUIManager.Instance.OpenMenu();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIMenuOpen();
    }

    public string GetInteractionPrompt() => LocalizationSettings.StringDatabase.GetLocalizedString("InteractionPromptsTable", "Prompt_Vending");

    public void OnHoverEnter()
    {
        if (machineRenderer != null && hoverLayer != -1) machineRenderer.gameObject.layer = hoverLayer;
    }

    public void OnHoverExit()
    {
        if (machineRenderer != null && hoverLayer != -1)
        {
            if (machineRenderer.gameObject.layer == hoverLayer) machineRenderer.gameObject.layer = originalLayer;
        }
    }
}