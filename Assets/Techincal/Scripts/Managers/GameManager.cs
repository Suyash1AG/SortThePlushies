using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Ending Sequence References")]
    public Transform playerCamera;
    public GameObject canvas;
    public Image fadeToBlackPanel;
    public RectTransform creditsPanel;

    [Header("Game State"), HideInInspector]
    public bool isPaused = false;

    [Header("Economy & Stats")]
    public float currentCurrency = 0f;
    [HideInInspector] public int totalItems = 0;
    [HideInInspector] public int placedItems = 0;
    [HideInInspector] public int totalRows = 0;
    [HideInInspector] public int filledRows = 0;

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

        OnStatsChanged += CheckWinCondition;

        NotifyUI();
        Debug.Log($"GameManager Boot: Found {totalItems} total items in scene. Added {groundItems.Count} to ground list.");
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

    public void CheckWinCondition()
    {
        if (placedItems >= totalItems && filledRows >= totalRows)
        {
            StartCoroutine(EndingCinematicRoutine());
        }
    }

    private IEnumerator EndingCinematicRoutine()
    {
        // 1. DISABLE PLAYER CONTROL
        // Turn off player movement, ability inputs, and the UI canvas so the screen is clean.
        FindAnyObjectByType<PlayerController>().enabled = false;
        FindAnyObjectByType<PlayerController>().GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        FindAnyObjectByType<PlayerInteraction>().enabled = false;
        FindAnyObjectByType<PlayerAbilities>().enabled = false;
        FindAnyObjectByType<InputManager>().enabled = false;
        canvas.SetActive(false);

        yield return new WaitForSeconds(1.5f);

        // 2. THE SHOWCASE CAMERA SWEEP
        // unparent the camera from the player and move it to the showcase angle
        playerCamera.SetParent(null);
        playerCamera.transform.position = new Vector3(6.65f, 1.62f, -6.65f);
        playerCamera.transform.rotation = Quaternion.Euler(new Vector3(0, 0, 0));

        yield return new WaitForSeconds(0.5f);

        // 3. ADMIRE THE WORK
        // Let the player bask in their perfectly organized room
        LeanTween.move(playerCamera.gameObject, new Vector3(14.92f, 1.62f, -6.65f), 7.5f).setEaseInOutSine();
        yield return new WaitForSeconds(7.5f);

        playerCamera.transform.position = new Vector3(14.5f, 1.62f, -6.39f); 
        playerCamera.transform.rotation = Quaternion.Euler(new Vector3(0, 90, 0));
        LeanTween.move(playerCamera.gameObject, new Vector3(14.5f, 1.62f, -14.86f), 7.5f).setEaseInOutSine();
        yield return new WaitForSeconds(7.5f);

        playerCamera.transform.position = new Vector3(6.5f, 5.5f, -11.25f); 
        playerCamera.transform.rotation = Quaternion.Euler(new Vector3(90, 0, 0));
        LeanTween.move(playerCamera.gameObject, new Vector3(12.5f, 5.5f, -11.25f), 7.5f).setEaseInOutSine();
        yield return new WaitForSeconds(7.5f);

        // 4. FADE TO BLACK
        fadeToBlackPanel.gameObject.SetActive(true);
        LeanTween.value(fadeToBlackPanel.gameObject, 0f, 1f, 2f).setOnUpdate((float val) => { fadeToBlackPanel.color = new Color(0, 0, 0, val); });
        yield return new WaitForSeconds(2.5f);

        // 5. ROLL CREDITS
        // Assuming creditsText starts below the screen, tween it upwards
        creditsPanel.gameObject.SetActive(true);
        LeanTween.moveY(creditsPanel, 2400f, 15f).setEaseLinear(); // Adjust 2400f based on your canvas height
        yield return new WaitForSeconds(15f);

        // Wipe the save file so the next playthrough starts fresh
        if (SaveManager.Instance != null) SaveManager.Instance.DeleteSaveFile();

        // 6. BACK TO MAIN MENU
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
}