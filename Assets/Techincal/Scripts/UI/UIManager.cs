using UnityEngine;
using TMPro;
using System.Text;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Crosshair Prompts")]
    public TextMeshProUGUI promptText;

    [Header("Top Left Stats")]
    public TextMeshProUGUI itemStatsText;
    public TextMeshProUGUI rowStatsText;
    public TextMeshProUGUI currencyText;

    [Header("Inventory List")]
    public TextMeshProUGUI inventoryListText;
    public TextMeshProUGUI inventoryCapacityText;

    private PlayerInventory playerInventory;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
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

        HidePrompt();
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

            listBuilder.AppendLine($"<color={hexColor}>{boldStart}{item.data.itemName}{boldEnd}</color>");
        }

        inventoryListText.text = listBuilder.ToString();
        inventoryCapacityText.text = $"{playerInventory.heldItems.Count}/{playerInventory.maxCapacity}";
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