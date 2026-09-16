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

    private void Start()
    {
        // Tell the manager this item exists
        if (SleepManager.Instance != null)
        {
            SleepManager.Instance.RegisterItem(this);
        }
    }

    private void OnDestroy()
    {
        // Tell the manager to stop tracking it if it gets destroyed
        if (SleepManager.Instance != null)
        {
            SleepManager.Instance.UnregisterItem(this);
        }
    }

    public void UpdatePhysics(ItemState state)
    {
        currentState = state;
        if (state == ItemState.InHand || state == ItemState.HiddenInInventory || state == ItemState.CorrectlyPlacedOnShelf || state == ItemState.IncorrectlyPlacedOnShelf)
        {
            rb.isKinematic = true;
            col.enabled = false; // Disabled so shelf colliders handle the clicks!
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