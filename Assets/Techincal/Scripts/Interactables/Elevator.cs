using UnityEngine;

public class Elevator : MonoBehaviour, IInteractable
{
    [SerializeField] private BoxCollider col;
    [SerializeField] private GameObject canvas;

    private void OnEnable()
    {
        col.enabled = true;
        canvas.SetActive(true);
    }

    public void Interact() => GameManager.Instance.EndCredit();

    public string GetInteractionPrompt()
    {
        return "Use Elevator";
    }

    public void OnHoverEnter() { }

    public void OnHoverExit() { }
}
