using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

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

    [Header("Global Materials")]
    public Material masterItemBaseMaterial;
    public Material masterItemHighlightMaterial;
    public Material masterShelfBaseMaterial;
    public Material masterShelfHighlightMaterial;

    [Header("Global Item Tracking"), HideInInspector]
    public List<InteractableItem> groundItems = new List<InteractableItem>();

    [Header("Global Lists"), HideInInspector]
    public List<ShelfManager> allShelves = new List<ShelfManager>();

    public event Action OnStatsChanged;
    public event Action<bool> OnPauseStateChanged;
    [HideInInspector] public PlayerController playerController;
    private InputManager inputManager;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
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

        allShelves = FindObjectsByType<ShelfManager>().ToList();

        inputManager = FindAnyObjectByType<InputManager>();
        playerController = FindAnyObjectByType<PlayerController>();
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
        if (isPaused) ResumeGame(true);
        else PauseGame(true);
    }

    public void PauseGame(bool isGlobalPause)
    {
        isPaused = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (inputManager != null) inputManager.EnableUIMode();
        if (isGlobalPause) OnPauseStateChanged?.Invoke(true);
    }

    public void ResumeGame(bool isGlobalPause)
    {
        isPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (inputManager != null) inputManager.EnablePlayerMode();
        if(isGlobalPause) OnPauseStateChanged?.Invoke(false);
    }

    public void AddCurrency(float amount) { currentCurrency += amount; NotifyUI(); }
    public void RemoveCurrency(float amount) { currentCurrency -= amount; NotifyUI(); }
    public void UpdatePlacedItems(int amount) { placedItems += amount; NotifyUI(); }
    public void UpdateFilledRows(int amount) { filledRows += amount; NotifyUI(); }
    public void NotifyUI() => OnStatsChanged?.Invoke();
}