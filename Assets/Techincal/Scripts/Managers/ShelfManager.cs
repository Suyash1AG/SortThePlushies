using UnityEngine;
using System.Collections.Generic;

public class ShelfManager : MonoBehaviour
{
    [Header("Allowed Types for this Entire Shelf")]
    public List<ItemType> acceptedTypes;

    [Header("Highlight for placeable items in a row")]
    public GameObject highlightPrefab;

    private int originalLayer;
    private int outlineLayer;

    // Cache the rows so the Scanner doesn't burn CPU checking components
    private ShelfRow[] childRows;

    private void Awake()
    {
        childRows = GetComponentsInChildren<ShelfRow>();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.allShelves.Add(this);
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
        foreach (ShelfRow row in childRows)
        {
            // ShelfRow.CanAcceptItem already checks if the row is full or locked to a different type
            if (row.CanAcceptItem(type)) return true;
        }

        return false; // All rows are full or locked
    }

    public void StartHighlight()
    {
        if (outlineLayer != -1)
        {
            gameObject.layer = outlineLayer;
        }
    }

    public void StopHighlight() => gameObject.layer = originalLayer;
}