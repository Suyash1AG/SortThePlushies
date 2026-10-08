using UnityEngine;

public class ShopTerminal : MonoBehaviour, IInteractable
{
    [SerializeField] private MeshRenderer renderer;

    private int originalLayer;
    private int hoverLayer;

    private void Start()
    {
        if (renderer != null) originalLayer = renderer.gameObject.layer;
        hoverLayer = LayerMask.NameToLayer("HoverOutlinedInteractable");
    }

    public void Interact()
    {
        UpgradeUIManager.Instance.OpenMenu();
        AudioManager.Instance.PlayUIMenuOpen();
    }

    public string GetInteractionPrompt() => "Open Upgrades PC";
    public void OnHoverEnter()
    {
        if (renderer != null && hoverLayer != -1) renderer.gameObject.layer = hoverLayer;
    }

    public void OnHoverExit()
    {
        if (renderer != null && hoverLayer != -1)
        {
            // Only revert if this specific layer was applied
            if (renderer.gameObject.layer == hoverLayer)
            {
                renderer.gameObject.layer = originalLayer;
            }
        }
    }
}