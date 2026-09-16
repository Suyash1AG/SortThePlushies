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

            // If we are looking at something new
            if (interactable != currentHoverTarget)
            {
                currentHoverTarget?.OnHoverExit(); // Tell old target we looked away
                currentHoverTarget = interactable;
                currentHoverTarget.OnHoverEnter(); // Tell new target we are looking
            }
        }
        else
        {
            // If we look at nothing, clear the target
            if (currentHoverTarget != null)
            {
                currentHoverTarget.OnHoverExit();
                currentHoverTarget = null;
            }
        }
    }

    private void HandleInteract()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableLayer))
        {
            if (hit.collider.TryGetComponent<IInteractable>(out IInteractable interactable))
            {
                if (hit.collider.TryGetComponent<InteractableItem>(out InteractableItem item) && item.currentState == ItemState.OnGround)
                {
                    inventory.AddItem(item); // Left-click ground item -> Pick up
                }
                else
                {
                    interactable.Interact(); // Left-click ShelfRow -> Place
                }
            }
        }
    }

    private void HandleThrow()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableLayer))
        {
            if (hit.collider.TryGetComponent<ShelfRow>(out ShelfRow row))
            {
                row.PopItemOffShelf(); // Right-click ShelfRow -> Take item back
                return;
            }
        }

        // If not looking at a shelf, throw normally
        inventory.ThrowCurrentItem(throwForce, playerCamera.transform);
    }
}