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
    public GameObject highlightPrefab;
    private GameObject currentHighlight;
    private bool isHovered = false;

    private InteractableItem[] placedItems;
    private int currentItemCount = 0;
    private PlayerInventory playerInventory;

    // Dynamic Locking
    private ItemType lockedType = ItemType.None;

    private void Start()
    {
        playerInventory = FindAnyObjectByType<PlayerInventory>();
        placedItems = new InteractableItem[itemsPerRow * depthRows];

        if (highlightPrefab != null)
        {
            currentHighlight = Instantiate(highlightPrefab, transform);
            currentHighlight.SetActive(false);
        }
    }

    public void Interact()
    {
        // If hand is empty, we cannot place anything
        if (playerInventory.heldItems.Count == 0)
        {
            return;
        }

        if (currentItemCount >= placedItems.Length)
        {
            Debug.Log("Row is full!");
            return;
        }

        // Peek at the active item in inventory 
        // (Assuming the active item is the last one in the list based on our inventory logic)
        InteractableItem itemToPeek = playerInventory.heldItems[playerInventory.heldItems.Count - 1];

        if (currentItemCount == 0)
        {
            // First item: Must be accepted by the parent shelf
            if (parentShelf != null && !parentShelf.acceptedTypes.Contains(itemToPeek.data.itemType))
            {
                Debug.Log("Parent shelf rejects this type!");
                return;
            }
        }
        else
        {
            // Subsequent items: Must match the locked type for this row[cite: 2]
            if (itemToPeek.data.itemType != lockedType)
            {
                Debug.Log($"This row is locked to {lockedType}!");
                return;
            }
        }

        // If it passed the checks, extract and place it!
        InteractableItem itemToPlace = playerInventory.ExtractCurrentItem();
        if (itemToPlace == null) return;

        if (currentItemCount == 0) lockedType = itemToPlace.data.itemType;

        PlaceItem(itemToPlace);
    }

    private void PlaceItem(InteractableItem item)
    {
        Vector3 targetLocalPos = GetSlotPosition(currentItemCount);

        placedItems[currentItemCount] = item;
        currentItemCount++;

        item.transform.SetParent(transform);
        item.currentRow = this;

        // Economy Check[cite: 2]
        bool isCorrect = true;
        if (parentShelf != null)
        {
            isCorrect = parentShelf.acceptedTypes.Contains(item.data.itemType);
        }

        ItemState newState = isCorrect ? ItemState.CorrectlyPlacedOnShelf : ItemState.IncorrectlyPlacedOnShelf;
        item.UpdatePhysics(newState);

        // Award currency for correct placement[cite: 2]
        if (newState == ItemState.CorrectlyPlacedOnShelf)
        {
            GameManager.Instance.AddCurrency(item.data.currencyValue);
        }

        // Explicitly cancel any lingering inventory tweens!
        LeanTween.cancel(item.gameObject);

        LeanTween.moveLocal(item.gameObject, targetLocalPos, 0.3f).setEaseOutQuad();
        LeanTween.rotateLocal(item.gameObject, Vector3.zero, 0.3f).setEaseOutQuad();

        UpdateHighlightPosition();
    }

    public void PopItemOffShelf()
    {
        if (currentItemCount <= 0) return;

        InteractableItem itemToTake = placedItems[currentItemCount - 1];

        // Deduct currency if it was placed correctly[cite: 2]
        if (itemToTake.currentState == ItemState.CorrectlyPlacedOnShelf)
        {
            GameManager.Instance.RemoveCurrency(itemToTake.data.currencyValue);
        }

        placedItems[currentItemCount - 1] = null;
        currentItemCount--;
        itemToTake.currentRow = null;

        // Unlock row if empty
        if (currentItemCount == 0) lockedType = ItemType.None;

        playerInventory.AddItem(itemToTake);
        UpdateHighlightPosition();
    }

    private Vector3 GetSlotPosition(int index)
    {
        int row = index / itemsPerRow;
        int col = index % itemsPerRow;
        return startOffset + new Vector3(col * spacing.x, 0, row * spacing.z);
    }

    private void UpdateHighlightPosition()
    {
        if (currentHighlight == null || !isHovered)
        {
            if (currentHighlight != null) currentHighlight.SetActive(false);
            return;
        }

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