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

    [Header("Cooldown Images (Filled)")]
    [SerializeField] private Image catnipCooldownImg;
    [SerializeField] private Image blackHoleCooldownImg;
    [SerializeField] private Image energyCooldownImg;
    [SerializeField] private Image telekinesisCooldownImg;

    [Header("Cooldown Durations")]
    public float catnipCooldown = 95f;
    public float blackHoleCooldown = 20f;
    public float energyCooldown = 65f;
    public float telekinesisCooldown = 65f;

    // Active Timers
    private float catnipTimer = 0f;
    private float blackHoleTimer = 0f;
    private float energyTimer = 0f;
    private float telekinesisTimer = 0f;

    // Pending Consumption Locks
    private bool isCatnipPending = false;
    private bool isBlackHolePending = false;
    private bool isEnergyPending = false;
    private bool isTelekinesisPending = false;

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

        // Ensure UI visuals start empty and deactivated
        if (catnipCooldownImg != null) { catnipCooldownImg.fillAmount = 0f; catnipCooldownImg.gameObject.SetActive(false); }
        if (blackHoleCooldownImg != null) { blackHoleCooldownImg.fillAmount = 0f; blackHoleCooldownImg.gameObject.SetActive(false); }
        if (energyCooldownImg != null) { energyCooldownImg.fillAmount = 0f; energyCooldownImg.gameObject.SetActive(false); }
        if (telekinesisCooldownImg != null) { telekinesisCooldownImg.fillAmount = 0f; telekinesisCooldownImg.gameObject.SetActive(false); }

        RefreshPricesUI();
    }

    private void Update()
    {
        // Using unscaledDeltaTime allows timers to tick down even when Time.timeScale is 0 (Menu Open)
        if (catnipTimer > 0 && !isCatnipPending)
        {
            catnipTimer -= Time.unscaledDeltaTime;
            if (catnipCooldownImg != null) catnipCooldownImg.fillAmount = catnipTimer / catnipCooldown;
            if (catnipTimer <= 0)
            {
                if (catnipCooldownImg != null) catnipCooldownImg.gameObject.SetActive(false);
                if (IsMenuOpen) RefreshPricesUI();
            }
        }

        if (blackHoleTimer > 0 && !isBlackHolePending)
        {
            blackHoleTimer -= Time.unscaledDeltaTime;
            if (blackHoleCooldownImg != null) blackHoleCooldownImg.fillAmount = blackHoleTimer / blackHoleCooldown;
            if (blackHoleTimer <= 0)
            {
                if (blackHoleCooldownImg != null) blackHoleCooldownImg.gameObject.SetActive(false);
                if (IsMenuOpen) RefreshPricesUI();
            }
        }

        if (energyTimer > 0 && !isEnergyPending)
        {
            energyTimer -= Time.unscaledDeltaTime;
            if (energyCooldownImg != null) energyCooldownImg.fillAmount = energyTimer / energyCooldown;
            if (energyTimer <= 0)
            {
                if (energyCooldownImg != null) energyCooldownImg.gameObject.SetActive(false);
                if (IsMenuOpen) RefreshPricesUI();
            }
        }

        if (telekinesisTimer > 0 && !isTelekinesisPending)
        {
            telekinesisTimer -= Time.unscaledDeltaTime;
            if (telekinesisCooldownImg != null) telekinesisCooldownImg.fillAmount = telekinesisTimer / telekinesisCooldown;
            if (telekinesisTimer <= 0)
            {
                if (telekinesisCooldownImg != null) telekinesisCooldownImg.gameObject.SetActive(false);
                if (IsMenuOpen) RefreshPricesUI();
            }
        }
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
        if (IsOnCooldown(type)) return;

        bool success = BuffManager.Instance.TryPurchase(type);
        if (success)
        {
            StartCooldown(type);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUISuccess();
            RefreshPricesUI();
        }
        else
        {
            Debug.Log("Not enough currency.");
        }
    }

    private bool IsOnCooldown(BuffType type)
    {
        switch (type)
        {
            case BuffType.Catnip: return catnipTimer > 0 || isCatnipPending;
            case BuffType.BlackHoleBin: return blackHoleTimer > 0 || isBlackHolePending;
            case BuffType.EnergyDrink: return energyTimer > 0 || isEnergyPending;
            case BuffType.Telekinesis: return telekinesisTimer > 0 || isTelekinesisPending;
            default: return false;
        }
    }

    private void StartCooldown(BuffType type)
    {
        switch (type)
        {
            case BuffType.Catnip:
                catnipTimer = catnipCooldown;
                isCatnipPending = true;
                if (catnipCooldownImg != null) { catnipCooldownImg.fillAmount = 1f; catnipCooldownImg.gameObject.SetActive(true); }
                break;
            case BuffType.BlackHoleBin:
                blackHoleTimer = blackHoleCooldown;
                isBlackHolePending = true;
                if (blackHoleCooldownImg != null) { blackHoleCooldownImg.fillAmount = 1f; blackHoleCooldownImg.gameObject.SetActive(true); }
                break;
            case BuffType.EnergyDrink:
                energyTimer = energyCooldown;
                isEnergyPending = true;
                if (energyCooldownImg != null) { energyCooldownImg.fillAmount = 1f; energyCooldownImg.gameObject.SetActive(true); }
                break;
            case BuffType.Telekinesis:
                telekinesisTimer = telekinesisCooldown;
                isTelekinesisPending = true;
                if (telekinesisCooldownImg != null) { telekinesisCooldownImg.fillAmount = 1f; telekinesisCooldownImg.gameObject.SetActive(true); }
                break;
        }
    }

    public void NotifyDrinkConsumed(BuffType type)
    {
        switch (type)
        {
            case BuffType.Catnip: isCatnipPending = false; break;
            case BuffType.BlackHoleBin: isBlackHolePending = false; break;
            case BuffType.EnergyDrink: isEnergyPending = false; break;
            case BuffType.Telekinesis: isTelekinesisPending = false; break;
        }

        // 1. Check for the Caffeine Driven achievement
        if (type == BuffType.EnergyDrink)
        {
            GameEvents.OnEnergyDrinkConsumed?.Invoke();
        }

        // 2. Check for the Madness achievement
        CheckMadnessAchievement();
    }

    private void CheckMadnessAchievement()
    {
        // A buff is "active" if its timer is running AND the player has physically consumed it (not pending on the floor)
        bool catnipActive = catnipTimer > 0 && !isCatnipPending;
        bool blackHoleActive = blackHoleTimer > 0 && !isBlackHolePending;
        bool energyActive = energyTimer > 0 && !isEnergyPending;
        bool telekinesisActive = telekinesisTimer > 0 && !isTelekinesisPending;

        if (catnipActive && blackHoleActive && energyActive && telekinesisActive)
        {
            GameEvents.OnMadnessAchieved?.Invoke();
        }
    }

    public void RefreshPricesUI()
    {
        float currentCoins = GameManager.Instance != null ? GameManager.Instance.currentCurrency : 0f;
        BuffManager bm = BuffManager.Instance;

        if (bm == null) return;

        UpdateButton(catnipText, bm.catnipCost, currentCoins, IsOnCooldown(BuffType.Catnip));
        UpdateButton(blackHoleText, bm.blackHoleCost, currentCoins, IsOnCooldown(BuffType.BlackHoleBin));
        UpdateButton(energyText, bm.energyDrinkCost, currentCoins, IsOnCooldown(BuffType.EnergyDrink));
        UpdateButton(telekinesisText, bm.telekinesisCost, currentCoins, IsOnCooldown(BuffType.Telekinesis));

        Button catnipButton = catnipText.GetComponentInParent<Button>();
        if (!UpgradeManager.Instance.hasCat && catnipButton != null) catnipButton.interactable = false;
    }

    private void UpdateButton(TextMeshProUGUI textElement, float cost, float currentCoins, bool isOnCooldown)
    {
        if (textElement == null) return;

        Button btn = textElement.GetComponentInParent<Button>();
        if (btn == null) return;

        textElement.text = $"$ {cost}";

        if (currentCoins >= cost && !isOnCooldown)
        {
            btn.interactable = true;
        }
        else
        {
            btn.interactable = false;
        }
    }
}