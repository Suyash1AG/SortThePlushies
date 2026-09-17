using UnityEngine;
using System;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game State"), HideInInspector]
    public bool isPaused = false;

    [Header("Economy & Stats")]
    public float currentCurrency = 0f;
    public int totalItems = 0;
    public int placedItems = 0;
    public int totalRows = 0;
    public int filledRows = 0;

    [Header("Global Item Tracking")]
    public List<InteractableItem> groundItems = new List<InteractableItem>();

    public event Action OnStatsChanged;
    private InputManager inputManager;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if(groundItems == null)
        {
            InteractableItem[] allItems = FindObjectsByType<InteractableItem>();
            totalItems = allItems.Length;
            totalRows = FindObjectsByType<ShelfRow>().Length;

            foreach (var item in allItems)
            {
                if (item.currentState == ItemState.OnGround)
                {
                    groundItems.Add(item);
                }
            }
        }

        inputManager = FindAnyObjectByType<InputManager>();
        if (inputManager != null)
        {
            inputManager.OnPausePressed += TogglePause;
        }

        NotifyUI();
    }

    private void OnDestroy()
    {
        if (inputManager != null)
        {
            inputManager.OnPausePressed -= TogglePause;
        }
    }

    public void RegisterGroundItem(InteractableItem item)
    {
        if (!groundItems.Contains(item)) groundItems.Add(item);
    }

    public void UnregisterGroundItem(InteractableItem item)
    {
        if (groundItems.Contains(item)) groundItems.Remove(item);
    }

    private void TogglePause()
    {
        if (isPaused)
        {
            ResumeGame();
            // TODO: Hide your regular Pause Menu UI here
        }
        else
        {
            PauseGame();
            // TODO: Show your regular Pause Menu UI here
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (inputManager != null) inputManager.EnableUIMode();
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (inputManager != null) inputManager.EnablePlayerMode();
    }

    public void AddCurrency(float amount) { currentCurrency += amount; NotifyUI(); }
    public void RemoveCurrency(float amount) { currentCurrency -= amount; NotifyUI(); }
    public void UpdatePlacedItems(int amount) { placedItems += amount; NotifyUI(); }
    public void UpdateFilledRows(int amount) { filledRows += amount; NotifyUI(); }
    public void NotifyUI() => OnStatsChanged?.Invoke();
}