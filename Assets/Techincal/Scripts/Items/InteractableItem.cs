using UnityEngine;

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
    private float lastImpactTime;

    public ItemData data;
    public ItemState currentState = ItemState.OnGround;

    // Static so all 4000 items share one memory block
    private static MaterialPropertyBlock propBlock;

    // Cache the shader property ID for maximum performance. 
    private static readonly int ColorHash = Shader.PropertyToID("_BaseColor");

    [HideInInspector] public ShelfRow currentRow;

    private void Awake()
    {
        originalScale = transform.localScale;

        if (itemRenderer != null) propBlock ??= new MaterialPropertyBlock();
        originalColor = itemRenderer.sharedMaterial.color;

        // Shifted from Start to Awake to guarantee the layer is cached before SaveManager loads
        if (itemRenderer != null)
        {
            originalLayer = itemRenderer.gameObject.layer;
        }
        outlineLayer = LayerMask.NameToLayer("OutlinedInteractable");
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
        }

        originalY = transform.position.y;

        activeTweenId = LeanTween.moveY(gameObject, originalY + 2f, 1.5f)
            .setLoopPingPong()
            .setEaseInOutSine().id;
    }

    public void SetColor(Color newColor)
    {
        if (itemRenderer != null)
        {
            itemRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(ColorHash, newColor);
            itemRenderer.SetPropertyBlock(propBlock);
        }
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
        SetColor(originalColor);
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

            if (impactForce > 0.5f && Time.time > lastImpactTime + 0.1f)
            {
                AudioManager.Instance.PlayItemImpact(transform.position, impactForce);
                lastImpactTime = Time.time;
            }
        }
    }

    public void Interact() { }
    public string GetInteractionPrompt() => $"Grab {data.itemName}";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
}