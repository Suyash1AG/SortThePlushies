public interface IInteractable
{
    void Interact();
    string GetInteractionPrompt();
    void OnHoverEnter();
    void OnHoverExit();
}