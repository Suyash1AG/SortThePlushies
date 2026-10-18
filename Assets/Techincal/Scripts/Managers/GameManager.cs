using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Ending Sequence References")]
    [SerializeField] private Transform cinematicCamera;
    [SerializeField] private GameObject playerCamera, canvas;
    [SerializeField] private Image fadeToBlackPanel;
    [SerializeField] private RectTransform creditsPanel;
    [SerializeField] private Elevator elevator;

    [Header("Demo References")]
    [SerializeField] private GameObject demoEndCanvas;

    [Header("Nameplate Materials")]
    public Material correctIncompleteRowMaterial;
    public Material incorrectRowMaterial;
    public Material correctFullRowMaterial;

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
    private bool hasGameEnded = false;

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
        if (hasGameEnded) return;
        if (PlatformManager.fullGameBuild)
        {
            if (placedItems >= totalItems && filledRows >= totalRows)
            {
                hasGameEnded = true;
                StartCoroutine(EndingCinematicRoutine());
            }
        }
        else if (PlatformManager.demoBuild)
        {
            if (placedItems >= 20 || filledRows >= 1)
            {
                hasGameEnded = true;
                DemoEnd();
            }
        }
    }

    private void DemoEnd()
    {
        FindAnyObjectByType<PlayerController>().enabled = false;
        FindAnyObjectByType<PlayerController>().GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        FindAnyObjectByType<PlayerInteraction>().enabled = false;
        FindAnyObjectByType<PlayerAbilities>().enabled = false;
        FindAnyObjectByType<InputManager>().enabled = false;
        canvas.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Instantiate(demoEndCanvas);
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

        // 2. THE SHOWCASE CAMERA SETUP
        // deactivate playerCamera and active the cinematicCamera and move it to the showcase angle
        playerCamera.SetActive(false);
        cinematicCamera.gameObject.SetActive(true);
        cinematicCamera.transform.position = new Vector3(16.75f, 1.75f, -50);
        cinematicCamera.transform.rotation = Quaternion.Euler(new Vector3(0f, 90f, 0f));

        yield return new WaitForSeconds(0.5f);

        // 3. ADMIRE THE WORK
        // Let the player bask in their perfectly organized room
        LeanTween.move(cinematicCamera.gameObject, new Vector3(16.75f, 1.75f, -0.75f), 7.5f).setEaseInOutSine();
        yield return new WaitForSeconds(7.5f);

        cinematicCamera.transform.position = new Vector3(14f, 1.75f, -0.75f); 
        cinematicCamera.transform.rotation = Quaternion.Euler(new Vector3(0f, 270f, 0f));
        LeanTween.move(cinematicCamera.gameObject, new Vector3(14f, 1.75f, -50f), 7.5f).setEaseInOutSine();
        yield return new WaitForSeconds(7.5f);

        cinematicCamera.transform.position = new Vector3(5.8f, 1.75f, -56f);
        cinematicCamera.transform.rotation = Quaternion.Euler(new Vector3(0f, 0f, 0f));
        LeanTween.move(cinematicCamera.gameObject, new Vector3(5.8f, 1.75f, 0f), 7.5f).setEaseInOutSine();
        yield return new WaitForSeconds(7.5f);

        elevator.enabled = true;

        cinematicCamera.transform.position = new Vector3(20.5f, 1.722f, -55.12f);
        cinematicCamera.transform.rotation = Quaternion.Euler(new Vector3(0f, 90f, 0f));
        LeanTween.move(cinematicCamera.gameObject, new Vector3(20f, 1.722f, -55.12f), 2.5f).setEaseInOutSine();
        yield return new WaitForSeconds(2.5f);

        yield return new WaitForSeconds(1f);
        playerCamera.SetActive(true);
        cinematicCamera.gameObject.SetActive(false);

        // 1. ENABLE PLAYER CONTROL
        // Turn on player movement and the UI canvas.
        FindAnyObjectByType<PlayerController>().enabled = true;
        FindAnyObjectByType<PlayerController>().GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        FindAnyObjectByType<PlayerInteraction>().enabled = true;
        FindAnyObjectByType<InputManager>().enabled = true;
        canvas.SetActive(true);
    }

    public void EndCredit() => StartCoroutine(EndCreditsRoutine());

    private IEnumerator EndCreditsRoutine()
    {
        // 1. DISABLE PLAYER CONTROL
        // Turn off player movement, ability inputs, and the UI canvas so the screen is clean.
        FindAnyObjectByType<PlayerController>().enabled = false;
        FindAnyObjectByType<PlayerController>().GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        FindAnyObjectByType<PlayerInteraction>().enabled = false;
        FindAnyObjectByType<PlayerAbilities>().enabled = false;
        FindAnyObjectByType<InputManager>().enabled = false;
        canvas.SetActive(false);

        // 2. FADE TO BLACK
        fadeToBlackPanel.gameObject.SetActive(true);
        AudioManager.Instance.FadeOutMusic(2f);
        LeanTween.value(fadeToBlackPanel.gameObject, 0f, 1f, 2f).setOnUpdate((float val) => { fadeToBlackPanel.color = new Color(0, 0, 0, val); });
        yield return new WaitForSeconds(2.5f);

        // 3. ROLL CREDITS
        // creditsText starts below the screen, tween it upwards
        creditsPanel.gameObject.SetActive(true);
        LeanTween.moveY(creditsPanel, 2000f, 15f).setEaseLinear();
        yield return new WaitForSeconds(15f);

        // Wipe the save file so the next playthrough starts fresh
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.DeleteSaveFile();
            PlayerPrefs.DeleteKey("TutorialCompleted");
        }

        // 4. BACK TO MAIN MENU
        SceneTransitionManager.Instance.LoadSceneAsync(1);
    }
}