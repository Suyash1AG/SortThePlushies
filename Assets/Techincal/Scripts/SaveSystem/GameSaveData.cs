using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameSaveData
{
    public PlayerSaveData playerData = new PlayerSaveData();
    public List<ItemSaveData> items = new List<ItemSaveData>();
    public List<ShelfSaveData> shelves = new List<ShelfSaveData>();
}

[Serializable]
public class PlayerSaveData
{
    public float currency;

    // Upgrades
    public bool hasSprint, hasLongerReach, hasThrowAutoSort;
    public int capacityLevel;
    public bool hasPiedPiper, hasMagnet, hasStickyTape, hasScanner;
    public bool hasCat;
    public int feedCatLevel;

    // Inventory Tracking
    public List<string> inventoryItemIDs = new List<string>();
}

[Serializable]
public class ItemSaveData
{
    public string id;
    public Vector3 position;
    public Quaternion rotation;
    public ItemState state;
}

[Serializable]
public class ShelfSaveData
{
    public string id;
    public ItemType lockedType;
    public List<string> placedItemIDs = new List<string>(); // Order matters for visual slots
}