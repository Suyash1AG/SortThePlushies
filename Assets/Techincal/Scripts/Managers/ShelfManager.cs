using UnityEngine;
using System.Collections.Generic;

public class ShelfManager : MonoBehaviour
{
    [Header("Refrences")]
    [SerializeField] private MeshRenderer shelfRenderer;

    [Header("Allowed Types for this Entire Shelf")]
    public List<ItemType> acceptedTypes;

    [Header("Highlight for placeable items in a row")]
    public GameObject highlightPrefab;

    [Header("All rows of this shelf")]
    public ShelfRow[] rows;

    private int originalLayer;
    private int outlineLayer;
    private Bounds originalBounds;

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.allShelves.Add(this);
        }

        if (shelfRenderer != null)
        {
            originalBounds = shelfRenderer.localBounds;
        }

        originalLayer = gameObject.layer;
        outlineLayer = LayerMask.NameToLayer("Outlined");
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.allShelves.Remove(this);
        }
    }

    // Original basic check
    public bool CanAcceptItem(ItemType type)
    {
        return acceptedTypes != null && acceptedTypes.Contains(type);
    }

    // Dedicated Scanner & Auto-Sort check
    public bool HasAvailableSpace(ItemType type)
    {
        // 1. Decline immediately if the shelf doesn't allow this item type at all
        if (!CanAcceptItem(type)) return false;

        // 2. Iterate through cached rows to see if any have physical space
        foreach (ShelfRow row in rows)
        {
            // ShelfRow.CanAcceptItem already checks if the row is full or locked to a different type
            if (row.CanAcceptItem(type)) return true;
        }

        return false; // All rows are full or locked
    }

    public void StartHighlight()
    {
        if (outlineLayer != -1 && shelfRenderer != null)
        {
            gameObject.layer = outlineLayer;
            // Defeat the GPU Resident Drawer occlusion
            shelfRenderer.localBounds = new Bounds(originalBounds.center, originalBounds.size * 10f);
        }
    }

    public void StopHighlight()
    {
        if (shelfRenderer != null)
        {
            gameObject.layer = originalLayer;
            // Restore immediately to keep frame rates high
            shelfRenderer.localBounds = originalBounds;
        }
    }
}