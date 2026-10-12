using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private InputManager inputManager;
    [SerializeField] private CanvasGroup tutorialCanvas;
    [SerializeField] private GameObject[] InputPrompts;

    private int currentStepIndex = 0;
    private bool isTransitioning = false;

    private void Start()
    {
        if (PlayerPrefs.GetInt("TutorialCompleted", 0) == 1 || InputPrompts.Length == 0)
        {
            CompleteTutorial();
            return;
        }

        tutorialCanvas.gameObject.SetActive(true);
        UpdateUI();
    }

    private void OnEnable()
    {
        if (inputManager == null) return;

        // Subscribe to your existing InputManager events. 
        // Update these event names if yours are slightly different.
        inputManager.OnLookInput += HandleLookInput;
        inputManager.OnMoveInput += HandleMoveInput;
        inputManager.OnInteractPressed += HandleInteractInput;
        inputManager.OnThrowPressed += HandleThrowInput;
        inputManager.OnCycleInventory += HandleCycleInput;
        inputManager.OnCrouchInput += HandleCrouchInput;
    }

    private void OnDisable()
    {
        if (inputManager == null) return;

        inputManager.OnLookInput -= HandleLookInput;
        inputManager.OnMoveInput -= HandleMoveInput;
        inputManager.OnInteractPressed -= HandleInteractInput;
        inputManager.OnThrowPressed -= HandleThrowInput;
        inputManager.OnCycleInventory -= HandleCycleInput;
        inputManager.OnCrouchInput -= HandleCrouchInput;
    }

    // --- INPUT LISTENERS ---
    private void HandleLookInput(Vector2 lookVal)
    {
        if (isTransitioning || currentStepIndex >= InputPrompts.Length) return;

        // Step 0 (Look)
        if (currentStepIndex == 0 && lookVal.sqrMagnitude > 0.1f)
        {
            AdvanceStep();
        }
    }

    private void HandleMoveInput(Vector2 moveVal)
    {
        if (isTransitioning || currentStepIndex >= InputPrompts.Length) return;

        // Step 1 (Movement)
        if (currentStepIndex == 1 && moveVal.sqrMagnitude > 0.1f)
        {
            AdvanceStep();
        }
    }

    private void HandleInteractInput()
    {
        if (isTransitioning || currentStepIndex >= InputPrompts.Length) return;

        // Step 2 (Grab), Step 3 (Place), Step 4 (Terminal) all use the Interact button
        if (currentStepIndex == 2 || currentStepIndex == 3 || currentStepIndex == 4)
        {
            AdvanceStep();
        }
    }

    private void HandleThrowInput()
    {
        if (isTransitioning || currentStepIndex >= InputPrompts.Length) return;

        // Step 5 (Throw) and Step 6 (Take from shelf) both use the Throw button
        if (currentStepIndex == 5 || currentStepIndex == 6)
        {
            AdvanceStep();
        }
    }

    private void HandleCycleInput(float input)
    {
        if (isTransitioning || currentStepIndex >= InputPrompts.Length) return;

        // Step 7 (Cycle Items)
        if (currentStepIndex == 7)
        {
            AdvanceStep();
        }
    }

    private void HandleCrouchInput(bool input)
    {
        if (isTransitioning || currentStepIndex >= InputPrompts.Length) return;

        // Step 8 (Crouch)
        if (currentStepIndex == 8 && input)
        {
            AdvanceStep();
        }
    }

    // --- PROGRESSION LOGIC ---

    private void AdvanceStep()
    {
        currentStepIndex++;

        if (currentStepIndex >= InputPrompts.Length)
        {
            CompleteTutorial();
        }
        else
        {
            StartCoroutine(TransitionRoutine());
        }
    }

    private IEnumerator TransitionRoutine()
    {
        isTransitioning = true;

        // Optional: Briefly hide the UI or fade it out here so it feels like a new prompt
        LeanTween.cancel(tutorialCanvas.gameObject);
        LeanTween.alphaCanvas(tutorialCanvas, 0f, 0.5f);

        // Wait 0.5 seconds before accepting the next input so the player doesn't skip 2 steps with 1 click
        yield return new WaitForSeconds(0.5f);

        UpdateUI();
        LeanTween.cancel(tutorialCanvas.gameObject);
        LeanTween.alphaCanvas(tutorialCanvas, 1f, 0.5f);

        isTransitioning = false;
    }

    private void UpdateUI()
    {
        foreach (GameObject iP in InputPrompts) iP.SetActive(false);
        InputPrompts[currentStepIndex].SetActive(true);
    }

    private void CompleteTutorial()
    {
        tutorialCanvas.gameObject.SetActive(false);
        PlayerPrefs.SetInt("TutorialCompleted", 1);
        PlayerPrefs.Save();

        // Optional: Unsubscribe early since the tutorial is permanently done
        OnDisable();
    }
}