using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Crosshair Prompts")]
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("Top Left Stats")]
    [SerializeField] private TextMeshProUGUI itemStatsText;
    [SerializeField] private TextMeshProUGUI rowStatsText;
    [SerializeField] private TextMeshProUGUI currencyText;

    [Header("Inventory List")]
    [SerializeField] private TextMeshProUGUI inventoryListText;
    [SerializeField] private TextMeshProUGUI inventoryCapacityText;

    [Header("Ability Cooldown Overlays (Image Type: Filled)")]
    [SerializeField] private Image piperFill;
    [SerializeField] private Image magnetFill;
    [SerializeField] private Image tapeFill;
    [SerializeField] private Image scannerFill;

    [Header("Abilities Icons")]
    [SerializeField] private GameObject piperIcon;
    [SerializeField] private GameObject magnetIcon;
    [SerializeField] private GameObject tapeIcon;
    [SerializeField] private GameObject scannerIcon;
    [SerializeField] private HorizontalLayoutGroup horizontalLayoutGroup;

    private PlayerInventory playerInventory;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Ensure all overlays start invisible/empty
        if (piperFill) piperFill.fillAmount = 0;
        if (magnetFill) magnetFill.fillAmount = 0;
        if (tapeFill) tapeFill.fillAmount = 0;
        if (scannerFill) scannerFill.fillAmount = 0;
    }

    private void Start()
    {
        playerInventory = FindAnyObjectByType<PlayerInventory>();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStatsChanged += UpdateTopLeftStats;
            GameManager.Instance.NotifyUI();
        }

        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged += UpdateInventoryList;
            UpdateInventoryList();
        }

        UpdateAbilityIcons();
        HidePrompt();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStatsChanged -= UpdateTopLeftStats;
            GameManager.Instance.NotifyUI();
        }

        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= UpdateInventoryList;
            UpdateInventoryList();
        }
    }

    private void UpdateTopLeftStats()
    {
        itemStatsText.text = $"{GameManager.Instance.placedItems}/{GameManager.Instance.totalItems}";
        rowStatsText.text = $"{GameManager.Instance.filledRows}/{GameManager.Instance.totalRows}";
        currencyText.text = $"$ {GameManager.Instance.currentCurrency:F1}"; // Formats to match "$ 244.0"
    }

    private void UpdateInventoryList()
    {
        if (playerInventory == null) return;

        StringBuilder listBuilder = new StringBuilder();

        for (int i = 0; i < playerInventory.heldItems.Count; i++)
        {
            InteractableItem item = playerInventory.heldItems[i];

            // Check if this specific item is the active/equipped one
            bool isActive = (i == playerInventory.ActiveIndex);

            // Bright white and bold if active, faded gray if inactive
            string hexColor = isActive ? "#FFFFFF" : "#7A7A7A";
            string boldStart = isActive ? "<b>" : "";
            string boldEnd = isActive ? "</b>" : "";

            string localizedName = LocalizationSettings.StringDatabase.GetLocalizedString("ItemNamesTable", item.data.itemName);
            listBuilder.AppendLine($"<color={hexColor}>{boldStart}{localizedName}{boldEnd}</color>");
        }

        inventoryListText.text = listBuilder.ToString();
        inventoryCapacityText.text = $"{playerInventory.heldItems.Count}/{playerInventory.maxCapacity}";
    }

    public void UpdateAbilityIcons()
    {
        if (UpgradeManager.Instance.hasPiedPiper) piperIcon.SetActive(true);
        else piperIcon.SetActive(false);
        if (UpgradeManager.Instance.hasMagnet) magnetIcon.SetActive(true);
        else magnetIcon.SetActive(false);
        if (UpgradeManager.Instance.hasStickyTape) tapeIcon.SetActive(true);
        else tapeIcon.SetActive(false);
        if (UpgradeManager.Instance.hasScanner) scannerIcon.SetActive(true);
        else scannerIcon.SetActive(false);

        int activeAbilities = 0;
        for (int i = 0; i < horizontalLayoutGroup.transform.childCount; i++)
        {
            if (horizontalLayoutGroup.transform.GetChild(i).gameObject.activeSelf) activeAbilities++;
        }

        horizontalLayoutGroup.spacing = activeAbilities switch
        {
            2 => -1650,
            3 => -1525,
            4 => -1400,
            _ => -1650
        };
    }

    public void TriggerCooldown(int abilityIndex, float cooldownTime)
    {
        Image targetFill = abilityIndex switch
        {
            1 => piperFill,
            2 => magnetFill,
            3 => tapeFill,
            4 => scannerFill,
            _ => null
        };

        if (targetFill != null)
        {
            StartCoroutine(CooldownRoutine(targetFill, cooldownTime));
        }
    }

    private IEnumerator CooldownRoutine(Image fillImage, float duration)
    {
        float elapsed = 0f;
        fillImage.fillAmount = 1f; // Fully darkened

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            // Shrink the dark overlay like a clock wiping away
            fillImage.fillAmount = 1f - (elapsed / duration);
            yield return null;
        }

        fillImage.fillAmount = 0f; // Ready

        // Trigger the ready sound!
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUICooldownReady();
        }
    }

    public void ShowPrompt(string message)
    {
        if (promptText != null) { promptText.text = message; promptText.gameObject.SetActive(true); }
    }

    public void HidePrompt()
    {
        if (promptText != null) promptText.gameObject.SetActive(false);
    }
}