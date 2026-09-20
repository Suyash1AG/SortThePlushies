using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public PlayerInventory inventory;

    [Header("Settings")]
    public float interactionDistance = 3f;
    public float throwForce = 10f;
    public LayerMask interactableLayer; // Assign this to an "Interactable" layer in Unity

    private IInteractable currentHoverTarget;
    private InputManager inputManager;

    private void Awake()
    {
        inputManager = GetComponent<InputManager>();
    }

    private void OnEnable()
    {
        inputManager.OnInteractPressed += HandleInteract;
        inputManager.OnThrowPressed += HandleThrow;
    }

    private void OnDisable()
    {
        inputManager.OnInteractPressed -= HandleInteract;
        inputManager.OnThrowPressed -= HandleThrow;
    }

    private void Update()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableLayer))
        {
            IInteractable interactable = hit.collider.GetComponent<IInteractable>();

            if (interactable != currentHoverTarget)
            {
                currentHoverTarget?.OnHoverExit();
                currentHoverTarget = interactable;
                currentHoverTarget.OnHoverEnter();
            }

            // Push the interactable's prompt to the UI
            if (currentHoverTarget != null && UIManager.Instance != null)
            {
                UIManager.Instance.ShowPrompt(currentHoverTarget.GetInteractionPrompt());
            }
        }
        else
        {
            if (currentHoverTarget != null)
            {
                currentHoverTarget.OnHoverExit();
                currentHoverTarget = null;

                // Hide the prompt when looking at nothing
                if (UIManager.Instance != null) UIManager.Instance.HidePrompt();
            }
        }
    }

    public void RefreshHoveredShelf()
    {
        if (currentHoverTarget is ShelfRow row) row.UpdateHighlightPosition();
    }

    private void HandleInteract() // Left Click
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableLayer))
        {
            // If clicking a ground item -> Pick up
            if (hit.collider.TryGetComponent<InteractableItem>(out InteractableItem item) && item.currentState == ItemState.OnGround)
            {
                if (inventory.CanAddItem())
                {
                    SleepManager.Instance.WakeItemsAtPosition(item.transform.position);
                    inventory.AddItem(item);
                }
            }
            // If clicking a shelf row -> Place
            else if (hit.collider.TryGetComponent<ShelfRow>(out ShelfRow row))
            {
                if (inventory.heldItems.Count > 0)
                {
                    InteractableItem peekItem = inventory.heldItems[inventory.ActiveIndex];

                    if (row.CanAcceptItem(peekItem.data.itemType))
                    {
                        InteractableItem itemToPlace = inventory.ExtractCurrentItem();
                        row.PlaceItem(itemToPlace);
                    }
                    else
                    {
                        Debug.Log("Shelf rejected this item type!");
                    }
                }
            }
            else if(hit.collider.TryGetComponent<IInteractable>(out IInteractable interactable))
            {
                interactable.Interact();
            }
        }
    }

    private void HandleThrow() // Right Click
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        // If right-clicking a shelf row -> Take
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableLayer))
        {
            if (hit.collider.TryGetComponent<ShelfRow>(out ShelfRow row))
            {
                if (inventory.CanAddItem())
                {
                    InteractableItem takenItem = row.TakeItem();
                    if (takenItem != null)
                    {
                        inventory.AddItem(takenItem);
                    }
                }
                else
                {
                    Debug.Log("Cannot take item: Inventory full!");
                }
                return;
            }
        }

        // If not looking at a shelf, throw normally
        if (inventory.heldItems.Count > 0)
        {
            inventory.ThrowCurrentItem(throwForce, playerCamera.transform);
        }
    }
}