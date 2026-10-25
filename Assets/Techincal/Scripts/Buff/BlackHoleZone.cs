using UnityEngine;

public class BlackHoleZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<InteractableItem>(out InteractableItem item))
        {
            if (item.currentState != ItemState.Thrown && item.currentState != ItemState.OnGround) return;

            // 4. Find the best row and place it
            ShelfRow bestRow = FindBestRow(item.data.itemType);
            if (bestRow != null)
            {
                bestRow.PlaceItem(item);
                GameEvents.OnBlackHoleSwallowed?.Invoke();
            }
        }
    }

    private ShelfRow FindBestRow(ItemType type)
    {
        ShelfRow emptyRowFallback = null;

        // Route to the correct shelf instantly
        foreach (ShelfManager shelf in GameManager.Instance.allShelves)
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