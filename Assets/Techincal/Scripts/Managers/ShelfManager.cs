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

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.allShelves.Add(this);
        }

        // Cache the layers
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

    public bool CanAcceptItem(ItemType type)
    {
        return acceptedTypes != null && acceptedTypes.Contains(type);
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