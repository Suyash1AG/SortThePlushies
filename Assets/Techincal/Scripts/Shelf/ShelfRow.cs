using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider))]
public class ShelfRow : MonoBehaviour, IInteractable
{
    [SerializeField] private string uniqueID;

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

    [Header("Nameplate UI (3D TMP)")]
    [SerializeField] private MeshRenderer nameplateRenderer;
    [SerializeField] private TextMeshPro nameplateText;

    private InteractableItem currentlyHoveredRowItem;
    private InteractableItem[] placedItems;
    private PlayerInventory inventory;
    private int currentItemCount = 0;
    private ItemType lockedType = ItemType.None;
    private Vector3 placedItemRot = new Vector3(0f, 180f, 0f);

    public string UniqueID => uniqueID;
    public InteractableItem[] PlacedItems => placedItems;
    public ItemType LockedType => lockedType;
    public int CurrentItemCount { get { return currentItemCount; } private set { } }

    private void Awake()
    {
        // Initialize the array before ANY Start() methods run
        placedItems = new InteractableItem[itemsPerRow * depthRows];
    }

    private void Start()
    {
        inventory = FindAnyObjectByType<PlayerInventory>();

        if (parentShelf.highlightPrefab != null)
        {
            currentHighlight = Instantiate(parentShelf.highlightPrefab, transform);
            currentHighlight.SetActive(false);
        }

        UpdateNameplate();
    }

    // The player asks the shelf if it can take this specific item
    public bool CanAcceptItem(ItemType typeToPlace)
    {
        if (currentItemCount >= placedItems.Length) return false; // Row full

        if (currentItemCount == 0) return true;

        // If it already has items, it must perfectly match the locked type
        return typeToPlace == lockedType;
    }

    public bool CanAcceptItemByAutoSort(ItemType typeToPlace)
    {
        // Hide if row is full
        if (currentItemCount >= placedItems.Length) return false;

        // Hide if the item is not in the parent shelf's accepted types
        if (parentShelf != null && !parentShelf.acceptedTypes.Contains(typeToPlace)) return false;

        // Hide if the row already contains a different item type
        if (currentItemCount > 0 && typeToPlace != lockedType) return false;

        return true;
    }

    private bool ShouldShowHighlight(ItemType typeToPlace)
    {
        // Hide if row is full
        if (currentItemCount >= placedItems.Length) return false;

        // Hide if the item is not in the parent shelf's accepted types
        if (parentShelf != null && !parentShelf.acceptedTypes.Contains(typeToPlace)) return false;

        // Hide if the row already contains a different item type
        if (currentItemCount > 0 && typeToPlace != lockedType) return false;

        return true;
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

        GameManager.Instance.UnregisterGroundItem(item);

        // Explicitly cancel any lingering inventory tweens!
        LeanTween.cancel(item.gameObject);
        LeanTween.moveLocal(item.gameObject, targetLocalPos, 0.3f).setEaseOutQuad();
        LeanTween.rotateLocal(item.gameObject, placedItemRot, 0.3f).setEaseOutQuad().setOnComplete(
            () =>
            {
                if (item.currentState == ItemState.CorrectlyPlacedOnShelf)
                {
                    LeanTween.scale(item.gameObject, item.OriginalScale * 1.25f, 0.15f)
                    .setEaseOutQuad()
                    .setLoopPingPong(1);
                    AudioManager.Instance.PlayPlaceSound(item.transform.position);
                }
            });

        // Check for row completion AFTER placing the item AND making sure the row is filled with CORRECT ITEMS
        if (currentItemCount == placedItems.Length && parentShelf.CanAcceptItem(lockedType))
        {
            GameManager.Instance.UpdateFilledRows(1);

            // Wait exactly 0.3s for the final item to physically slot into place
            LeanTween.delayedCall(gameObject, 0.3f, () =>
            {
                // Double-check the row is STILL full (in case the player snatched an item mid-slide)
                if (currentItemCount == placedItems.Length)
                {
                    CelebrateRowCompletion();
                }
            });
        }

        UpdateHighlightPosition();
        UpdateRowItemHover();
        UpdateNameplate();
    }

    private void CelebrateRowCompletion()
    {
        // Schedule the sound to play once per column, matching the visual wave delay
        if (AudioManager.Instance != null)
        {
            for (int col = 0; col < itemsPerRow; col++)
            {
                float delay = col * 0.11f;
                LeanTween.delayedCall(gameObject, delay, () =>
                {
                    AudioManager.Instance.PlayRowCompleteSound(transform.position);
                });
            }
        }

        for (int i = 0; i < placedItems.Length; i++)
        {
            InteractableItem item = placedItems[i];
            if (item == null) continue;

            // 1. Cancel active tweens locally before starting new ones
            LeanTween.cancel(item.gameObject);

            // 2. Delegate the actual state reset to the item
            item.ResetVisuals();

            // Synchronize the front and back rows using the modulo operator
            int columnIndex = i % itemsPerRow;
            float delay = columnIndex * 0.11f;

            // 3. The Vertical Hop (Pop up and drop back down)
            float startY = item.transform.localPosition.y;
            LeanTween.moveLocalY(item.gameObject, startY + 0.05f, 0.25f)
                .setEaseOutQuad()
                .setLoopPingPong(1)
                .setDelay(delay);

            // 4. Animate scale (Bounce)
            LeanTween.scale(item.gameObject, item.OriginalScale * 1.25f, 0.25f)
                .setEaseOutQuad()
                .setLoopPingPong(1)
                .setDelay(delay);
        }

        SaveManager.Instance.SaveGame();
    }

    // The player forces the shelf to give up its top item
    public InteractableItem TakeItem()
    {
        if (currentItemCount <= 0) return null;

        // If the row was completely CORRECTLY full before we took this, subtract a filled row
        if (currentItemCount == placedItems.Length && parentShelf.CanAcceptItem(lockedType))
        {
            GameManager.Instance.UpdateFilledRows(-1);
        }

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

        // INTERRUPT PROTECTION: Instantly kill the celebration tweens on the taken item
        LeanTween.cancel(itemToTake.gameObject);
        itemToTake.ResetVisuals();
        ClearRowItemHover();

        UpdateHighlightPosition();
        UpdateRowItemHover();
        UpdateNameplate();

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

        if (inventory == null || inventory.heldItems.Count == 0)
        {
            currentHighlight.SetActive(false);
            return;
        }

        InteractableItem currentItem = inventory.heldItems[inventory.ActiveIndex];

        if (!ShouldShowHighlight(currentItem.data.itemType))
        {
            currentHighlight.SetActive(false);
            return;
        }

        // Morph the highlight to match the held item's mesh and size
        MeshFilter highlightMeshFilter = currentHighlight.GetComponent<MeshFilter>();
        MeshFilter heldItemMeshFilter = currentItem.GetComponentInChildren<MeshFilter>();

        if (highlightMeshFilter != null && heldItemMeshFilter != null)
        {
            highlightMeshFilter.sharedMesh = heldItemMeshFilter.sharedMesh;
            currentHighlight.transform.localScale = currentItem.OriginalScale;
        }

        for (int i = 0; i < placedItems.Length; i++)
        {
            if (placedItems[i] == null)
            {
                currentHighlight.SetActive(true);
                currentHighlight.transform.localPosition = GetSlotPosition(i);
                currentHighlight.transform.localRotation = Quaternion.Euler(placedItemRot);
                return;
            }
        }
        currentHighlight.SetActive(false);
    }

    public void OnHoverEnter()
    {
        isHovered = true;
        UpdateHighlightPosition();
        UpdateRowItemHover(); // Shift outline to the last item
    }

    public void OnHoverExit()
    {
        isHovered = false;
        if (currentHighlight != null) currentHighlight.SetActive(false);
        ClearRowItemHover(); // Turn off the item outline
    }

    public string GetInteractionPrompt() => "Interact with Row";

    public void LoadItemSilently(InteractableItem item)
    {
        if (currentItemCount == 0) lockedType = item.data.itemType;

        Vector3 targetLocalPos = GetSlotPosition(currentItemCount);
        placedItems[currentItemCount] = item;
        currentItemCount++;

        item.transform.SetParent(transform);
        item.currentRow = this;

        // Snap immediately, no tweens
        item.transform.localPosition = targetLocalPos;
        item.transform.localRotation = Quaternion.Euler(placedItemRot);

        UpdateNameplate();
    }

    private void UpdateRowItemHover()
    {
        ClearRowItemHover(); // Reset previous

        if (isHovered && currentItemCount > 0)
        {
            currentlyHoveredRowItem = placedItems[currentItemCount - 1];
            if (currentlyHoveredRowItem != null)
            {
                currentlyHoveredRowItem.OnHoverEnter();
            }
        }
    }

    private void ClearRowItemHover()
    {
        if (currentlyHoveredRowItem != null)
        {
            currentlyHoveredRowItem.OnHoverExit();
            currentlyHoveredRowItem = null;
        }
    }

    private void UpdateNameplate()
    {
        if (nameplateRenderer == null || nameplateText == null) return;

        // 1. Empty Row: Completely disable the nameplate object
        if (currentItemCount == 0)
        {
            nameplateRenderer.gameObject.SetActive(false);
            return;
        }

        // 2. Populated Row: Enable the object and set text
        if (!nameplateRenderer.gameObject.activeSelf)
        {
            nameplateRenderer.gameObject.SetActive(true);
        }
        nameplateText.text = PlacedItems[0].data.itemName;

        // 3. Evaluate State and fetch materials from GameManager
        bool isCorrectType = parentShelf != null &&
                             parentShelf.acceptedTypes != null &&
                             parentShelf.acceptedTypes.Contains(lockedType);
        bool isFull = currentItemCount == placedItems.Length;

        if (GameManager.Instance != null)
        {
            if (!isCorrectType)
            {
                nameplateRenderer.sharedMaterial = GameManager.Instance.incorrectRowMaterial; // Red
            }
            else if (isFull)
            {
                nameplateRenderer.sharedMaterial = GameManager.Instance.correctFullRowMaterial; // Yellow
            }
            else
            {
                nameplateRenderer.sharedMaterial = GameManager.Instance.correctIncompleteRowMaterial; // White
            }
        }
    }
}