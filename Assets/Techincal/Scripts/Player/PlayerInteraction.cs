using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerInventory inventory;

    [Header("Settings")]
    public float interactionDistance = 3f;
    [SerializeField] private float throwForce = 10f;
    [SerializeField] private LayerMask interactableLayer; // Assign this to an "Interactable" layer in Unity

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
            // Pick up ground item
            if (hit.collider.TryGetComponent<InteractableItem>(out InteractableItem item) && item.currentState == ItemState.OnGround)
            {
                if (inventory.CanAddItem())
                {
                    inventory.AddItem(item);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayGrabSound();
                }
            }
            // Place item on shelf row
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
            // General Interaction
            else if (hit.collider.TryGetComponent<IInteractable>(out IInteractable interactable))
            {
                interactable.Interact();
            }
        }
    }

    private void HandleThrow() // Right Click
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        // Take item from shelf row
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
                        RefreshHoveredShelf();
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayGrabSound();
                    }
                }
                else
                {
                    Debug.Log("Cannot take item: Inventory full!");
                }
                return;
            }
        }

        // Throw normally if not looking at a shelf
        if (inventory.heldItems.Count > 0)
        {
            inventory.ThrowCurrentItem(throwForce, playerCamera.transform);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayThrowSound();
        }
    }

    public void ApplyTelekinesis(float duration) => StartCoroutine(TelekinesisRoutine(duration));

    private System.Collections.IEnumerator TelekinesisRoutine(float duration)
    {
        float oldDist = interactionDistance;
        interactionDistance = 1000f; // Effectively infinite

        yield return new WaitForSeconds(duration);

        interactionDistance = oldDist;
    }
}