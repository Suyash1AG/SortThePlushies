using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class AutoSortZone : MonoBehaviour
{
    [Header("Category Shelves")]
    [Tooltip("Drag all the ShelfManagers that belong to this category here.")]
    public List<ShelfManager> managedShelves;
    private List<ShelfRow> managedRows;

    private void Start()
    {
        managedRows = new List<ShelfRow>();
        foreach(ShelfManager shelfManager in managedShelves)
        {
            managedRows.AddRange(shelfManager.rows);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 1. Ensure the player actually owns the upgrade
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasThrowAutoSort) return;

        // 2. Check if the object entering the zone is a item
        if (other.TryGetComponent<InteractableItem>(out InteractableItem item))
        {
            // 3. Ignore items that are currently in the player's hand or on ground or already on a shelf
            if (item.currentState != ItemState.Thrown) return;

            // 4. Find the best row and place it
            ShelfRow bestRow = FindBestRow(item.data.itemType);
            if (bestRow != null)
            {
                bestRow.PlaceItem(item);
            }
        }
    }

    private ShelfRow FindBestRow(ItemType type)
    {
        ShelfRow emptyRowFallback = null;

        // Route to the correct shelf instantly
        foreach (ShelfManager shelf in managedShelves)
        {
            if (shelf.CanAcceptItem(type))
            {
                foreach (ShelfRow row in shelf.rows)
                {
                    if (row.CanAcceptItem(type))
                    {
                        // If it can accept the item AND it's not empty, it already has this type of item in it. Top priority!
                        if (row.CurrentItemCount > 0)
                        {
                            return row;
                        }
                        // Keep track of the first empty row we find as a backup
                        else if (emptyRowFallback == null)
                        {
                            emptyRowFallback = row;
                        }
                    }
                }
            }
        }

        // Returns the partially full row (handled above), or the empty row, or null if all are full/rejected
        return emptyRowFallback;
    }
}