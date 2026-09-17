using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Economy & Stats")]
    public float currentCurrency = 0f;
    public int totalItems = 0;
    public int placedItems = 0;
    public int totalRows = 0;
    public int filledRows = 0;

    public event Action OnStatsChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // Auto-count everything in the scene on startup
        totalItems = FindObjectsByType<InteractableItem>().Length;
        totalRows = FindObjectsByType<ShelfRow>().Length;
        NotifyUI();
    }

    public void AddCurrency(float amount) { currentCurrency += amount; NotifyUI(); }
    public void RemoveCurrency(float amount) { currentCurrency -= amount; NotifyUI(); }

    public void UpdatePlacedItems(int amount) { placedItems += amount; NotifyUI(); }
    public void UpdateFilledRows(int amount) { filledRows += amount; NotifyUI(); }

    public void NotifyUI() => OnStatsChanged?.Invoke();
}