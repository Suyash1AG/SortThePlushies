using UnityEngine;
using UnityEngine.InputSystem.XR;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("Passive Upgrades")]
    [HideInInspector] public bool hasSprint = false;
    [HideInInspector] public int capacityLevel = 1;
    [HideInInspector] public bool hasLongerReach = false;
    [HideInInspector] public bool hasThrowAutoSort = false;

    [Header("Active Abilities")]
    [HideInInspector] public bool hasPiedPiper = false;
    [HideInInspector] public bool hasMagnet = false;
    [HideInInspector] public bool hasStickyTape = false;
    [HideInInspector] public bool hasScanner = false;

    [Header("Companion")]
    [SerializeField] private CatCompanion cat;
    [SerializeField] private CagedCat cagedCat;
    [HideInInspector] public bool hasCat = false;
    [HideInInspector] public int feedCatLevel = 0;

    [Header("Costs")]
    public int sprintCost = 100;
    public int capacityBaseCost = 50;
    public int reachCost = 150;
    public int autoSortCost = 300;
    public int piedPiperCost = 200;
    public int magnetCost = 400;
    public int stickyTapeCost = 250;
    public int scannerCost = 150;
    public int catCost = 500;
    public int feedCatBaseCost = 100;

    private PlayerInventory inventory;
    private PlayerInteraction interaction;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        inventory = FindAnyObjectByType<PlayerInventory>();
        interaction = FindAnyObjectByType<PlayerInteraction>();
    }

    public int GetCost(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.Sprint: return hasSprint ? 0 : sprintCost;
            case UpgradeType.InventoryExpansion: return capacityBaseCost * capacityLevel;
            case UpgradeType.LongerReach: return hasLongerReach ? 0 : reachCost;
            case UpgradeType.ThrowAutoSort: return hasThrowAutoSort ? 0 : autoSortCost;
            case UpgradeType.PiedPiperMusicBox: return hasPiedPiper ? 0 : piedPiperCost;
            case UpgradeType.Magnet: return hasMagnet ? 0 : magnetCost;
            case UpgradeType.StickyTape: return hasStickyTape ? 0 : stickyTapeCost;
            case UpgradeType.Scanner: return hasScanner ? 0 : scannerCost;
            case UpgradeType.Cat: return hasCat ? 0 : catCost;
            case UpgradeType.FeedCat: return feedCatBaseCost * (feedCatLevel + 1);
            default: return 9999;
        }
    }

    public bool TryPurchase(UpgradeType type)
    {
        int cost = GetCost(type);
        if (cost == 0 || GameManager.Instance.currentCurrency < cost) return false;

        GameManager.Instance.RemoveCurrency(cost);

        switch (type)
        {
            case UpgradeType.Sprint: hasSprint = true; break;
            case UpgradeType.InventoryExpansion:
                capacityLevel++;
                inventory.maxCapacity = Mathf.Min(15, inventory.maxCapacity + 1);
                inventory.RefreshUI();
                break;
            case UpgradeType.LongerReach:
                hasLongerReach = true;
                interaction.interactionDistance += 2f;
                break;
            case UpgradeType.ThrowAutoSort: hasThrowAutoSort = true; break;
            case UpgradeType.PiedPiperMusicBox: hasPiedPiper = true; break;
            case UpgradeType.Magnet: hasMagnet = true; break;
            case UpgradeType.StickyTape: hasStickyTape = true; break;
            case UpgradeType.Scanner: hasScanner = true; break;
            case UpgradeType.Cat:
                hasCat = true;
                cagedCat.ReleaseCat();
                cat.gameObject.SetActive(true);
                break;
            case UpgradeType.FeedCat:
                feedCatLevel++;
                cat.FeedCat(1f);
                break;
        }
        GameEvents.OnUpgradePurchased?.Invoke();
        return true;
    }
}