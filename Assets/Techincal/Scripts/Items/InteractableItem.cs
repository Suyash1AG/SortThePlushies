using UnityEngine;

public class InteractableItem : MonoBehaviour, IInteractable
{
    public ItemData data;
    public ItemState currentState = ItemState.OnGround;

    private Rigidbody rb;
    private Collider col;
    [HideInInspector] public ShelfRow currentRow; // In case we need to reference its parent row later

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    public void UpdatePhysics(ItemState state)
    {
        currentState = state;
        if (state == ItemState.InHand || state == ItemState.HiddenInInventory || state == ItemState.CorrectlyPlacedOnShelf || state == ItemState.IncorrectlyPlacedOnShelf)
        {
            rb.isKinematic = true;
            col.enabled = false;
        }
        else if (state == ItemState.OnGround)
        {
            rb.isKinematic = false;
            col.enabled = true;
        }
    }

    public void Interact() { } // Handled by raycast directly for ground items
    public string GetInteractionPrompt() => $"Grab {data.itemName}";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
}