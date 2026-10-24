using UnityEngine;
using UnityEngine.Localization.Settings;

public class InteractableItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string uniqueID;

    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Collider col;
    [SerializeField] private MeshRenderer itemRenderer;

    [Header("Ability States")]
    [HideInInspector] public int activeTweenId = -1;
    [HideInInspector] public bool isTaped = false;

    private Vector3 originalScale;
    private Color originalColor;
    [HideInInspector] public Color OriginalColor => originalColor;
    [HideInInspector] public Vector3 OriginalScale => originalScale;
    [HideInInspector] public string UniqueID => uniqueID;

    private float originalY;
    private int originalLayer;
    private int outlineLayer;
    private int hoverLayer;
    private float lastImpactTime;
    private Bounds originalBounds;

    public ItemData data;
    public ItemState currentState = ItemState.OnGround;
    public Rigidbody Rb => rb;

    [HideInInspector] public ShelfRow currentRow;

    private void Awake()
    {
        originalScale = transform.localScale;

        originalColor = itemRenderer.sharedMaterial.color;

        // Shifted from Start to Awake to guarantee the layer is cached before SaveManager loads
        if (itemRenderer != null)
        {
            originalLayer = itemRenderer.gameObject.layer;
            originalBounds = itemRenderer.localBounds;
        }
        outlineLayer = LayerMask.NameToLayer("OutlinedInteractable");
        hoverLayer = LayerMask.NameToLayer("HoverOutlinedInteractable");
    }

    public void StartPiedPiperHover()
    {
        if (currentState != ItemState.OnGround || isTaped) return;

        if (rb != null)
        {
            rb.isKinematic = true;
        }

        if (itemRenderer != null && outlineLayer != -1)
        {
            itemRenderer.gameObject.layer = outlineLayer;
            // Make the bounds massive so the occlusion system never culls it
            itemRenderer.localBounds = new Bounds(originalBounds.center, originalBounds.size * 50f);
        }

        originalY = transform.position.y;

        activeTweenId = LeanTween.moveY(gameObject, originalY + 2f, 1.5f)
            .setLoopPingPong()
            .setEaseInOutSine().id;
    }

    public void ResetVisuals()
    {
        bool wasHovering = (activeTweenId != -1);

        if (wasHovering)
        {
            LeanTween.cancel(activeTweenId);
            activeTweenId = -1;
        }

        if (itemRenderer != null)
        {
            itemRenderer.gameObject.layer = originalLayer;
            // Shrink it back immediately so standard items don't ruin your FPS
            itemRenderer.localBounds = originalBounds;
        }

        if (wasHovering && currentState == ItemState.OnGround && !isTaped)
        {
            LeanTween.moveY(gameObject, originalY, 0.5f).setEaseOutQuad().setOnComplete(() =>
            {
                if (rb != null && currentState == ItemState.OnGround)
                {
                    rb.isKinematic = false;
                    rb.WakeUp();
                }
            });
        }

        transform.localScale = originalScale;
    }

    public void UpdatePhysics(ItemState state)
    {
        currentState = state;
        ResetVisuals();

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

        // Global dynamic impact audio
        if (AudioManager.Instance != null)
        {
            float impactForce = collision.relativeVelocity.sqrMagnitude;

            if (impactForce > 60f && Time.time > lastImpactTime + 0.1f)
            {
                AudioManager.Instance.PlayItemImpact(transform.position, impactForce);
                lastImpactTime = Time.time;
            }
        }
    }

    public void Interact() { }
    public string GetInteractionPrompt()
    {
        string localizedName = LocalizationSettings.StringDatabase.GetLocalizedString("ItemNamesTable", data.itemName);
        return $"Grab {localizedName}";
    }
    public void OnHoverEnter()
    {
        if (itemRenderer != null && hoverLayer != -1)
        {
            // Protect the Pied Piper outline from being overwritten
            if (itemRenderer.gameObject.layer != outlineLayer)
            {
                itemRenderer.gameObject.layer = hoverLayer;
            }
        }
    }

    public void OnHoverExit()
    {
        if (itemRenderer != null && hoverLayer != -1)
        {
            // Only revert if this specific layer was applied
            if (itemRenderer.gameObject.layer == hoverLayer)
            {
                itemRenderer.gameObject.layer = originalLayer;
            }
        }
    }
}