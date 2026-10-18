using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class BuffUIManager : MonoBehaviour
{
    public static BuffUIManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject buffPanel;

    [Header("Button Text Elements")]
    [SerializeField] private TextMeshProUGUI catnipText;
    [SerializeField] private TextMeshProUGUI blackHoleText;
    [SerializeField] private TextMeshProUGUI energyText;
    [SerializeField] private TextMeshProUGUI telekinesisText;

    public bool IsMenuOpen { get; private set; } = false;
    public Action OnMenuOpen;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        buffPanel.SetActive(false);
        RefreshPricesUI();
    }

    public void OpenMenu()
    {
        IsMenuOpen = true;
        buffPanel.SetActive(true);
        RefreshPricesUI();

        if (GameManager.Instance != null) GameManager.Instance.PauseGame(false);
        OnMenuOpen?.Invoke();
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        buffPanel.SetActive(false);

        if (GameManager.Instance != null) GameManager.Instance.ResumeGame(false);
    }

    // --- BUTTON CLICK METHODS ---
    public void BuyCatnip() => Purchase(BuffType.Catnip);
    public void BuyBlackHoleBin() => Purchase(BuffType.BlackHoleBin);
    public void BuyEnergyDrink() => Purchase(BuffType.EnergyDrink);
    public void BuyTelekinesis() => Purchase(BuffType.Telekinesis);

    private void Purchase(BuffType type)
    {
        bool success = BuffManager.Instance.TryPurchase(type);
        if (success)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUISuccess();
            RefreshPricesUI();
        }
        else
        {
            Debug.Log("Not enough currency.");
        }
    }

    public void RefreshPricesUI()
    {
        float currentCoins = GameManager.Instance != null ? GameManager.Instance.currentCurrency : 0f;
        BuffManager bm = BuffManager.Instance;

        if (bm == null) return;

        UpdateButton(catnipText, bm.catnipCost, currentCoins);
        UpdateButton(blackHoleText, bm.blackHoleCost, currentCoins);
        UpdateButton(energyText, bm.energyDrinkCost, currentCoins);
        UpdateButton(telekinesisText, bm.telekinesisCost, currentCoins);

        Button catnipButton = catnipText.GetComponentInParent<Button>();
        if (!UpgradeManager.Instance.hasCat && catnipButton != null) catnipButton.interactable = false;
    }

    private void UpdateButton(TextMeshProUGUI textElement, float cost, float currentCoins)
    {
        if (textElement == null) return;

        Button btn = textElement.GetComponentInParent<Button>();
        if (btn == null) return;

        textElement.text = $"$ {cost}";

        if (currentCoins >= cost)
        {
            btn.interactable = true;
        }
        else
        {
            btn.interactable = false;
        }
    }
}