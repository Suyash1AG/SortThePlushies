using UnityEditorInternal.Profiling.Memory.Experimental;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ShelfRow : MonoBehaviour, IInteractable
{
    [Header("References")]
    public ShelfManager parentShelf;

    [Header("Grid Layout")]
    public int itemsPerRow = 5;
    public int depthRows = 2;
    public Vector3 startOffset = new Vector3(-1f, 0, 0.5f);
    public Vector3 spacing = new Vector3(0.5f, 0, -0.5f);

    [Header("Visuals")]
    private GameObject currentHighlight;
    private bool isHovered = false;

    private InteractableItem[] placedItems;
    private int currentItemCount = 0;

    public int CurrentItemCount { get { return currentItemCount; } private set { } }

    // Dynamic Locking
    private ItemType lockedType = ItemType.None;

    private PlayerInventory inventory;

    private void Start()
    {
        inventory = FindAnyObjectByType<PlayerInventory>();
        placedItems = new InteractableItem[itemsPerRow * depthRows];

        if (parentShelf.highlightPrefab != null)
        {
            currentHighlight = Instantiate(parentShelf.highlightPrefab, transform);
            currentHighlight.SetActive(false);
        }
    }

    // The player asks the shelf if it can take this specific item
    public bool CanAcceptItem(ItemType typeToPlace)
    {
        if (currentItemCount >= placedItems.Length) return false; // Row full

        if (currentItemCount == 0)
        {
            // Ask the parent manager if this item is allowed here
            return parentShelf != null && parentShelf.CanAcceptItem(typeToPlace);
        }

        // If it already has items, it must perfectly match the locked type
        return typeToPlace == lockedType;
    }

    // The player forces the shelf to take the item
    public void PlaceItem(InteractableItem item)
    {
        if (currentItemCount == 0) lockedType = item.data.itemType;

        Vector3 targetLocalPos = GetSlotPosition(currentItemCount);
        placedItems[currentItemCount] = item;
        currentItemCount++;

        item.transform.SetParent(transform);
        item.currentRow = this;

        // Economy & Stats Check
        bool isCorrect = parentShelf != null && parentShelf.acceptedTypes.Contains(item.data.itemType);
        ItemState newState = isCorrect ? ItemState.CorrectlyPlacedOnShelf : ItemState.IncorrectlyPlacedOnShelf;
        item.UpdatePhysics(newState);

        // Award currency for correct placement
        if (newState == ItemState.CorrectlyPlacedOnShelf)
        {
            GameManager.Instance.AddCurrency(item.data.currencyValue);
            GameManager.Instance.UpdatePlacedItems(1);
        }

        // If this placement filled the row, notify the manager
        if (currentItemCount == placedItems.Length) GameManager.Instance.UpdateFilledRows(1);

        GameManager.Instance.UnregisterGroundItem(item);

        // Explicitly cancel any lingering inventory tweens!
        LeanTween.cancel(item.gameObject);

        LeanTween.moveLocal(item.gameObject, targetLocalPos, 0.3f).setEaseOutQuad();
        LeanTween.rotateLocal(item.gameObject, Vector3.zero, 0.3f).setEaseOutQuad();

        UpdateHighlightPosition();
    }

    // The player forces the shelf to give up its top item
    public InteractableItem TakeItem()
    {
        if (currentItemCount <= 0) return null;

        // If the row was completely full before we took this, subtract a filled row
        if (currentItemCount == placedItems.Length) GameManager.Instance.UpdateFilledRows(-1);

        InteractableItem itemToTake = placedItems[currentItemCount - 1];

        if (itemToTake.currentState == ItemState.CorrectlyPlacedOnShelf)
        {
            GameManager.Instance.RemoveCurrency(itemToTake.data.currencyValue);
            GameManager.Instance.UpdatePlacedItems(-1);
        }

        placedItems[currentItemCount - 1] = null;
        currentItemCount--;
        itemToTake.currentRow = null;

        // Unlock row if empty
        if (currentItemCount == 0) lockedType = ItemType.None;

        UpdateHighlightPosition();
        return itemToTake;
    }

    public void Interact()
    {
        // Intentionally left blank. PlayerInteraction handles the execution.
    }

    private Vector3 GetSlotPosition(int index)
    {
        int row = index / itemsPerRow;
        int col = index % itemsPerRow;
        return startOffset + new Vector3(col * spacing.x, 0, row * spacing.z);
    }

    public void UpdateHighlightPosition()
    {
        if (currentHighlight == null || !isHovered)
        {
            if (currentHighlight != null) currentHighlight.SetActive(false);
            return;
        }
        
        // 1. If hands are empty, no highlight
        if (inventory == null || inventory.heldItems.Count == 0)
        {
            currentHighlight.SetActive(false);
            return;
        }

        // 2. Check if the currently equipped item matches this shelf
        InteractableItem currentItem = inventory.heldItems[inventory.ActiveIndex];

        if (!CanAcceptItem(currentItem.data.itemType))
        {
            currentHighlight.SetActive(false);
            return;
        }

        // 3. If it matches, find the next empty slot
        for (int i = 0; i < placedItems.Length; i++)
        {
            if (placedItems[i] == null)
            {
                currentHighlight.SetActive(true);
                currentHighlight.transform.localPosition = GetSlotPosition(i);
                return;
            }
        }
        currentHighlight.SetActive(false);
    }

    public void OnHoverEnter()
    {
        isHovered = true;
        UpdateHighlightPosition();
    }

    public void OnHoverExit()
    {
        isHovered = false;
        if (currentHighlight != null) currentHighlight.SetActive(false);
    }

    public string GetInteractionPrompt() => "Interact with Row";
}