using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    private string SavePath => Application.persistentDataPath + "/gamesave.json";

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (File.Exists(SavePath)) LoadGame();
    }

    public void SaveGame()
    {
        GameSaveData data = new GameSaveData();

        // 1. Save Player Stats & Upgrades
        data.playerData.currency = GameManager.Instance.currentCurrency;

        UpgradeManager um = UpgradeManager.Instance;
        data.playerData.hasSprint = um.hasSprint;
        data.playerData.hasLongerReach = um.hasLongerReach;
        data.playerData.hasThrowAutoSort = um.hasThrowAutoSort;
        data.playerData.capacityLevel = um.capacityLevel;
        data.playerData.hasPiedPiper = um.hasPiedPiper;
        data.playerData.hasMagnet = um.hasMagnet;
        data.playerData.hasStickyTape = um.hasStickyTape;
        data.playerData.hasScanner = um.hasScanner;
        data.playerData.hasCat = um.hasCat;
        data.playerData.feedCatLevel = um.feedCatLevel;

        PlayerInventory inventory = FindAnyObjectByType<PlayerInventory>();
        foreach (var item in inventory.heldItems)
        {
            data.playerData.inventoryItemIDs.Add(item.UniqueID);
        }

        // 2. Save Items
        InteractableItem[] allItems = FindObjectsByType<InteractableItem>(FindObjectsInactive.Include);
        foreach (InteractableItem item in allItems)
        {
            ItemState safeState = item.currentState;

            // 1. Prevent Cat lock loops
            if (safeState == ItemState.PickedByCompanion)
            {
                safeState = ItemState.OnGround;
            }

            // 2. Prevent Magnet/Sticky Tape mid-air freezes
            if (safeState == ItemState.InHand && !data.playerData.inventoryItemIDs.Contains(item.UniqueID))
            {
                safeState = ItemState.OnGround;
            }

            ItemSaveData itemData = new ItemSaveData
            {
                id = item.UniqueID,
                position = item.transform.position,
                rotation = item.transform.rotation,
                state = safeState
            };
            data.items.Add(itemData);
        }

        // 3. Save Shelves
        ShelfRow[] allRows = FindObjectsByType<ShelfRow>(FindObjectsInactive.Include);
        foreach (ShelfRow row in allRows)
        {
            ShelfSaveData rowData = new ShelfSaveData { id = row.UniqueID };

            // Using the new public getter
            for (int i = 0; i < row.CurrentItemCount; i++)
            {
                if (row.PlacedItems[i] != null)
                {
                    rowData.placedItemIDs.Add(row.PlacedItems[i].UniqueID);
                }
            }

            data.shelves.Add(rowData);
        }

        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        Debug.Log("Game Saved: " + SavePath);
    }

    public void LoadGame()
    {
        if (!File.Exists(SavePath)) return;

        GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SavePath));

        Dictionary<string, InteractableItem> itemDict = FindObjectsByType<InteractableItem>(FindObjectsInactive.Include)
            .ToDictionary(i => i.UniqueID, i => i);
        Dictionary<string, ShelfRow> shelfDict = FindObjectsByType<ShelfRow>(FindObjectsInactive.Include)
            .ToDictionary(s => s.UniqueID, s => s);

        // 1. Restore Upgrades
        GameManager.Instance.currentCurrency = data.playerData.currency;
        UpgradeManager um = UpgradeManager.Instance;
        um.hasSprint = data.playerData.hasSprint;
        um.hasLongerReach = data.playerData.hasLongerReach;
        um.hasThrowAutoSort = data.playerData.hasThrowAutoSort;
        um.capacityLevel = data.playerData.capacityLevel;
        um.hasPiedPiper = data.playerData.hasPiedPiper;
        um.hasMagnet = data.playerData.hasMagnet;
        um.hasStickyTape = data.playerData.hasStickyTape;
        um.hasScanner = data.playerData.hasScanner;
        um.hasCat = data.playerData.hasCat;
        um.feedCatLevel = data.playerData.feedCatLevel;

        PlayerInventory inventory = FindAnyObjectByType<PlayerInventory>();
        inventory.maxCapacity = 5 + (data.playerData.capacityLevel - 1);
        inventory.heldItems.Clear();

        // --- APPLY ACTIVE UPGRADE LOGIC ---

        // Apply Longer Reach distance
        if (um.hasLongerReach)
        {
            FindAnyObjectByType<PlayerInteraction>().interactionDistance = 5f; // Base 3f + 2f upgrade
        }

        // Apply Cat Companion state & feed level
        CatCompanion cat = FindAnyObjectByType<CatCompanion>(FindObjectsInactive.Include);
        CagedCat cagedCat = FindAnyObjectByType<CagedCat>(FindObjectsInactive.Include);
        if (cat != null && cagedCat != null)
        {
            if (um.hasCat) cagedCat.ReleaseCat();
            cat.gameObject.SetActive(um.hasCat);

            if (um.hasCat && um.feedCatLevel > 0)
            {
                // Each feed level reduces cooldown by 1f, mirroring your TryPurchase logic
                cat.FeedCat(1f * um.feedCatLevel);
            }
        }
        // ----------------------------------

        GameManager.Instance.groundItems.Clear();
        GameManager.Instance.placedItems = 0;
        GameManager.Instance.filledRows = 0;

        // 2. Pre-process Ground Items
        foreach (ItemSaveData savedItem in data.items)
        {
            if (itemDict.TryGetValue(savedItem.id, out InteractableItem sceneItem))
            {
                sceneItem.transform.position = savedItem.position;
                sceneItem.transform.rotation = savedItem.rotation;
                sceneItem.UpdatePhysics(savedItem.state);

                if (savedItem.state == ItemState.OnGround || savedItem.state == ItemState.Thrown)
                {
                    sceneItem.transform.SetParent(null);
                    GameManager.Instance.RegisterGroundItem(sceneItem);
                }
            }
        }

        // 3. Reconstruct Shelves
        foreach (ShelfSaveData savedShelf in data.shelves)
        {
            if (shelfDict.TryGetValue(savedShelf.id, out ShelfRow row))
            {
                foreach (string itemId in savedShelf.placedItemIDs)
                {
                    if (itemDict.TryGetValue(itemId, out InteractableItem item))
                    {
                        // Using your public loader method
                        row.LoadItemSilently(item);
                        GameManager.Instance.UpdatePlacedItems(1);
                    }
                }

                // Update filled row global stats
                if (row.CurrentItemCount == (row.itemsPerRow * row.depthRows))
                {
                    GameManager.Instance.UpdateFilledRows(1);
                }
            }
        }

        // 4. Reconstruct Inventory
        foreach (string invId in data.playerData.inventoryItemIDs)
        {
            if (itemDict.TryGetValue(invId, out InteractableItem invItem))
            {
                invItem.transform.SetParent(inventory.activeHandPoint.parent);
                inventory.heldItems.Add(invItem);
                invItem.gameObject.SetActive(false);
            }
        }

        if (inventory.heldItems.Count > 0)
        {
            inventory.heldItems[0].gameObject.SetActive(true);
            inventory.heldItems[0].transform.localPosition = inventory.activeHandPoint.localPosition;
            inventory.heldItems[0].transform.localRotation = inventory.activeHandPoint.localRotation;
        }

        inventory.RefreshUI();
        GameManager.Instance.NotifyUI();

        // Force the UI to update the ability icons based on the loaded save data
        if (UpgradeUIManager.Instance != null) UpgradeUIManager.Instance.RefreshAllButtonTextsAndUI();
    }

    public void DeleteSaveFile()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log("Save file deleted - Game Completed!");
        }
    }
}