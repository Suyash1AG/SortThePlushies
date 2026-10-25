using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

public class ConsumableBottle : MonoBehaviour, IInteractable
{
    public BuffType buffType;
    [SerializeField] private string drinkName;
    [SerializeField] private MeshRenderer bottleRenderer;

    private int originalLayer;
    private int hoverLayer;

    private void Start()
    {
        if (bottleRenderer != null) originalLayer = bottleRenderer.gameObject.layer;
        hoverLayer = LayerMask.NameToLayer("HoverOutlinedInteractable");
    }

    public void Interact()
    {
        // Offload all processing to the manager
        BuffManager.Instance.ActivateBuff(buffType);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayConsumeSound();
        Destroy(gameObject);
    }

    public string GetInteractionPrompt()
    {
        string localizedAction = LocalizationSettings.StringDatabase.GetLocalizedString("InteractionPromptsTable", "Prompt_Consume");
        string localizedDrink = LocalizationSettings.StringDatabase.GetLocalizedString("ConsumableBottleTable", drinkName);

        // Concatenate them together with a space (e.g., "Consume" + " " + "Black Hole")
        return $"{localizedAction} {localizedDrink}";
    }

    public void OnHoverEnter()
    {
        if (bottleRenderer != null && hoverLayer != -1) bottleRenderer.gameObject.layer = hoverLayer;
    }

    public void OnHoverExit()
    {
        if (bottleRenderer != null && hoverLayer != -1)
        {
            if (bottleRenderer.gameObject.layer == hoverLayer) bottleRenderer.gameObject.layer = originalLayer;
        }
    }
}