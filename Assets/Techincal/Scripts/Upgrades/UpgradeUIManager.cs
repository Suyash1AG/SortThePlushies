using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class UpgradeUIManager : MonoBehaviour
{
    public static UpgradeUIManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject shopPanel;

    [Header("Button Colors")]
    [SerializeField] private Color maxedColor = Color.white;
    [SerializeField] private Color defaultColor = new Color(0.4f, 0.8f, 0.4f, 1f);

    [Header("Text Colors")]
    [SerializeField] private Color maxedTextColor = Color.white;
    [SerializeField] private Color defaultTextColor = new Color(0.4f, 0.4f, 0.4f, 1f);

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
    public Action OnMenuOpen;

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

        if (GameManager.Instance != null) GameManager.Instance.PauseGame(false);
        OnMenuOpen?.Invoke();
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        shopPanel.SetActive(false);

        if (GameManager.Instance != null) GameManager.Instance.ResumeGame(false);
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
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUISuccess();
            RefreshAllButtonTextsAndUI();
        }
        else
        {
            // UI Error sound completely removed
            Debug.Log("Not enough coins, or already maxed out.");
        }
    }

    public void RefreshAllButtonTextsAndUI()
    {
        UpgradeManager um = UpgradeManager.Instance;
        UIManager uIManager = UIManager.Instance;

        // Fetch current currency to determine affordability
        float currentCoins = GameManager.Instance != null ? GameManager.Instance.currentCurrency : 0f;

        // One-time passive upgrades
        UpdateButton(sprintText, um.hasSprint, um.sprintCost, currentCoins);
        UpdateButton(reachText, um.hasLongerReach, um.reachCost, currentCoins);
        UpdateButton(autoSortText, um.hasThrowAutoSort, um.autoSortCost, currentCoins);

        // Scaling passive upgrade
        bool maxCapacity = inventory != null && inventory.maxCapacity >= 15;
        UpdateButton(capacityText, maxCapacity, um.capacityBaseCost * um.capacityLevel, currentCoins);

        // Active Abilities
        UpdateButton(piedPiperText, um.hasPiedPiper, um.piedPiperCost, currentCoins);
        UpdateButton(magnetText, um.hasMagnet, um.magnetCost, currentCoins);
        UpdateButton(stickyTapeText, um.hasStickyTape, um.stickyTapeCost, currentCoins);
        UpdateButton(scannerText, um.hasScanner, um.scannerCost, currentCoins);

        // Companion
        UpdateButton(catText, um.hasCat, um.catCost, currentCoins);
        bool maxFeed = um.feedCatLevel >= 9;
        UpdateButton(feedCatText, maxFeed, um.feedCatBaseCost * (um.feedCatLevel + 1), currentCoins);
        Button feedCatButton = feedCatText.GetComponentInParent<Button>();
        if (!UpgradeManager.Instance.hasCat && feedCatButton != null) feedCatButton.interactable = false;

        if (uIManager != null) uIManager.UpdateAbilityIcons();
    }

    private void UpdateButton(TextMeshProUGUI textElement, bool isMaxed, float cost, float currentCoins)
    {
        if (textElement == null) return;

        // Fetch the Button component directly from the text element's parent
        Button btn = textElement.GetComponentInParent<Button>();
        if (btn == null) return;

        Image btnImage = btn.GetComponent<Image>();

        if (isMaxed)
        {
            textElement.text = "MAX";
            textElement.color = maxedTextColor;
            btn.interactable = false; // Prevents clicking and hovering

            // Apply the custom maxed-out color (e.g., green)
            if (btnImage != null) btnImage.color = maxedColor;
        }
        else
        {
            textElement.text = $"$ {cost}";
            textElement.color = defaultTextColor;

            // If they can't afford it, set interactable to false (Unity's disabled tint handles graying it out)
            btn.interactable = currentCoins >= cost;

            // Ensure color is reset if the player restarts or logic loops
            if (btnImage != null) btnImage.color = defaultColor;
        }
    }
}