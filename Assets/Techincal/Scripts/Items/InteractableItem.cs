using UnityEngine;

public class InteractableItem : MonoBehaviour, IInteractable
{
    [Header("Refrences")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Collider col;
    [SerializeField] private MeshRenderer itemRenderer;

    [Header("Ability States")]
    [HideInInspector] public int activeTweenId = -1;
    [HideInInspector] public bool isTaped = false;
    private bool wasKinematicBeforeHover = false;
    private float originalY;

    public ItemData data;
    public ItemState currentState = ItemState.OnGround;

    [HideInInspector] public ShelfRow currentRow;

    public void StartPiedPiperHover()
    {
        if (currentState != ItemState.OnGround || isTaped) return;

        if (rb != null)
        {
            wasKinematicBeforeHover = rb.isKinematic;
            rb.isKinematic = true;
        }

        // Direct swap using sharedMaterial (keeps instancing intact)
        if (itemRenderer != null && GameManager.Instance != null)
        {
            itemRenderer.sharedMaterial = GameManager.Instance.masterItemHighlightMaterial;
        }

        originalY = transform.position.y; // Cache the floor height

        activeTweenId = LeanTween.moveY(gameObject, originalY + 2f, 1.5f)
            .setLoopPingPong()
            .setEaseInOutSine().id;
    }

    public void ResetVisuals()
    {
        bool wasHovering = (activeTweenId != -1);

        // 1. Kill the ping-pong hover
        if (wasHovering)
        {
            LeanTween.cancel(activeTweenId);
            activeTweenId = -1;
        }

        // 2. Revert the material back using sharedMaterial
        if (itemRenderer != null && GameManager.Instance != null && GameManager.Instance.masterItemBaseMaterial != null)
        {
            itemRenderer.sharedMaterial = GameManager.Instance.masterItemBaseMaterial;
        }

        // 3. Smoothly drop it back down (Only if it's still on the floor and wasn't picked up mid-air)
        if (wasHovering && currentState == ItemState.OnGround && !isTaped)
        {
            LeanTween.moveY(gameObject, originalY, 0.5f).setEaseOutQuad().setOnComplete(() =>
            {
                // Once it touches down, wake up the physics engine
                if (rb != null && currentState == ItemState.OnGround)
                {
                    rb.isKinematic = false;
                    rb.WakeUp();
                }
            });
        }
    }

    public void UpdatePhysics(ItemState state)
    {
        currentState = state;
        ResetVisuals(); // Instantly strips visuals if picked up mid-hover

        if (state == ItemState.InHand || state == ItemState.HiddenInInventory || state == ItemState.CorrectlyPlacedOnShelf || state == ItemState.IncorrectlyPlacedOnShelf)
        {
            rb.isKinematic = true;
            col.enabled = false;
        }
        else if (state == ItemState.OnGround || state == ItemState.Thrown)
        {
            rb.isKinematic = false;
            col.enabled = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (currentState == ItemState.Thrown)
        {
            currentState = ItemState.OnGround;
            GameManager.Instance.RegisterGroundItem(this);
        }
    }

    public void Interact() { }
    public string GetInteractionPrompt() => $"Grab {data.itemName}";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
}