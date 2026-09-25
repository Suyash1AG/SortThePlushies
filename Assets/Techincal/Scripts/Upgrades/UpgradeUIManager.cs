using UnityEngine;
using TMPro;
using UnityEngine.UI;
public class UpgradeUIManager : MonoBehaviour
{
    public static UpgradeUIManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject shopPanel;

    [Header("Button Text Elements")]
    [SerializeField] private TextMeshProUGUI sprintText;
    [SerializeField] private TextMeshProUGUI capacityText;
    [SerializeField] private TextMeshProUGUI reachText;
    [SerializeField] private TextMeshProUGUI autoSortText;
    [SerializeField] private TextMeshProUGUI piedPiperText;
    [SerializeField] private TextMeshProUGUI magnetText;
    [SerializeField] private TextMeshProUGUI stickyTapeText;
    [SerializeField] private TextMeshProUGUI scannerText;
    [SerializeField] private TextMeshProUGUI catText;
    [SerializeField] private TextMeshProUGUI feedCatText;

    private PlayerInventory inventory;
    public bool IsMenuOpen { get; private set; } = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        shopPanel.SetActive(false);
        inventory = FindAnyObjectByType<PlayerInventory>();
        RefreshAllButtonTextsAndUI();
    }

    public void OpenMenu()
    {
        IsMenuOpen = true;
        shopPanel.SetActive(true);
        RefreshAllButtonTextsAndUI();

        GameManager.Instance.PauseGame(false); // Centralized call
    }

    // Link this method to your UI "Close" Button in the inspector!
    public void CloseMenu()
    {
        IsMenuOpen = false;
        shopPanel.SetActive(false);

        GameManager.Instance.ResumeGame(false); // Centralized call
    }

    // --- BUTTON CLICK METHODS ---
    public void BuySprint() => PurchaseAndUpdate(UpgradeType.Sprint);
    public void BuyCapacity() => PurchaseAndUpdate(UpgradeType.InventoryExpansion);
    public void BuyReach() => PurchaseAndUpdate(UpgradeType.LongerReach);
    public void BuyAutoSort() => PurchaseAndUpdate(UpgradeType.ThrowAutoSort);
    public void BuyPiedPiperMusicBox() => PurchaseAndUpdate(UpgradeType.PiedPiperMusicBox);
    public void BuyMagnet() => PurchaseAndUpdate(UpgradeType.Magnet);
    public void BuyStickyTape() => PurchaseAndUpdate(UpgradeType.StickyTape);
    public void BuyScanner() => PurchaseAndUpdate(UpgradeType.Scanner);
    public void BuyCat() => PurchaseAndUpdate(UpgradeType.Cat);
    public void BuyFeedCat() => PurchaseAndUpdate(UpgradeType.FeedCat);

    private void PurchaseAndUpdate(UpgradeType type)
    {
        bool success = UpgradeManager.Instance.TryPurchase(type);
        if (success)
        {
            RefreshAllButtonTextsAndUI();
        }
        else
        {
            // Optional: Play a negative buzzer sound or flash the screen red here
            Debug.Log("Not enough coins, or already maxed out.");
        }
    }

    private void RefreshAllButtonTextsAndUI()
    {
        UpgradeManager um = UpgradeManager.Instance;
        UIManager uIManager = UIManager.Instance;

        // One-time passive upgrades
        sprintText.text = um.hasSprint ? "MAX" : $"$ {um.sprintCost}";
        reachText.text = um.hasLongerReach ? "MAX" : $"$ {um.reachCost}";
        autoSortText.text = um.hasThrowAutoSort ? "MAX" : $"$ {um.autoSortCost}";

        // Scaling passive upgrade (Max 15 capacity per GDD)
        capacityText.text = (inventory != null && inventory.maxCapacity >= 15) ? "MAX" : $"$ {um.capacityBaseCost * um.capacityLevel}";

        // Active Abilities
        piedPiperText.text = um.hasPiedPiper ? "MAX" : $"$ {um.piedPiperCost}";
        magnetText.text = um.hasMagnet ? "MAX" : $"$ {um.magnetCost}";
        stickyTapeText.text = um.hasStickyTape ? "MAX" : $"$ {um.stickyTapeCost}";
        scannerText.text = um.hasScanner ? "MAX" : $"$ {um.scannerCost}";

        // Companion
        catText.text = um.hasCat ? "MAX" : $"$ {um.catCost}";
        // Assuming max feed cat level is 9 to bring 10s cooldown down to 1s
        feedCatText.text = (um.feedCatLevel >= 9) ? "MAX" : $"$ {um.feedCatBaseCost * (um.feedCatLevel + 1)}";

        uIManager.UpdateAbilityIcons();
    }
}