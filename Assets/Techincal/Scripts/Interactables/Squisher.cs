using UnityEngine;

public class Squisher : MonoBehaviour, IInteractable
{
    public void Interact() => AudioManager.Instance.PlayItemImpact(transform.position, 5f);

    public string GetInteractionPrompt() { return ""; }

    public void OnHoverEnter() { }

    public void OnHoverExit() { }

}
