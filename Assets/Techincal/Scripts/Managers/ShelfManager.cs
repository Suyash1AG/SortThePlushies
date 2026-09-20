using UnityEngine;
using System.Collections.Generic;

public class ShelfManager : MonoBehaviour
{
    [Header("Allowed Types for this Entire Shelf")]
    public List<ItemType> acceptedTypes;

    [Header("Visuals")]
    [Tooltip("Assign the main body/frame renderer of the shelf here")]
    public MeshRenderer shelfRenderer;

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.allShelves.Add(this);
        }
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
        if (shelfRenderer == null || GameManager.Instance == null || GameManager.Instance.masterShelfHighlightMaterial == null) return;

        // Swap to the master highlight material
        shelfRenderer.sharedMaterial = GameManager.Instance.masterShelfHighlightMaterial;
    }

    public void StopHighlight()
    {
        if (shelfRenderer == null || GameManager.Instance == null || GameManager.Instance.masterShelfBaseMaterial == null) return;

        // Revert to the master base material
        shelfRenderer.sharedMaterial = GameManager.Instance.masterShelfBaseMaterial;
    }
}