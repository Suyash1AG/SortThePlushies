using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Economy")]
    public int currentCurrency = 0;

    public event Action<int> OnCurrencyChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void AddCurrency(int amount)
    {
        currentCurrency += amount;
        OnCurrencyChanged?.Invoke(currentCurrency);
        Debug.Log($"Currency Added! Total: {currentCurrency}");
    }

    public void RemoveCurrency(int amount)
    {
        currentCurrency -= amount;
        if (currentCurrency < 0) currentCurrency = 0;
        OnCurrencyChanged?.Invoke(currentCurrency);
        Debug.Log($"Currency Removed! Total: {currentCurrency}");
    }
}