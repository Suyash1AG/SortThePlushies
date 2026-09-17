using UnityEngine;

public class ShopTerminal : MonoBehaviour, IInteractable
{
    public void Interact()
    {
        UpgradeUIManager.Instance.OpenMenu();
        Debug.Log("hello");
    }

    public string GetInteractionPrompt() => "Open Upgrades PC";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
}