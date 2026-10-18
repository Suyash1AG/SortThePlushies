using UnityEngine;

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

    public string GetInteractionPrompt() => $"Consume {drinkName}";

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