using UnityEngine;

[CreateAssetMenu(fileName = "New Item Data", menuName = "Item/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item Details")]
    public string itemName;
    public ItemType itemType;

    [Header("Economy")]
    public int currencyValue = 1;
}