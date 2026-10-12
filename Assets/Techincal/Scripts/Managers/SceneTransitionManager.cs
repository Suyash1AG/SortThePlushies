using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup transitionCanvasGroup;

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 0.5f;

    private bool isTransitioning = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Keeps the transitor alive across all scenes

            // Ensure the screen is clear when the game first starts
            transitionCanvasGroup.alpha = 0f;
            transitionCanvasGroup.gameObject.SetActive(false);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Loads a scene by name with a smooth fade transition.
    /// </summary>
    public void LoadSceneAsync(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName: sceneName));
    }

    /// <summary>
    /// Loads a scene by build index with a smooth fade transition.
    /// </summary>
    public void LoadSceneAsync(int sceneIndex)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneIndex: sceneIndex));
    }

    private IEnumerator TransitionRoutine(string sceneName = "", int sceneIndex = -1)
    {
        isTransitioning = true;

        // 1. Activate the canvas and block raycasts so the player can't click anything mid-transition
        transitionCanvasGroup.gameObject.SetActive(true);
        transitionCanvasGroup.blocksRaycasts = true;

        // 2. Fade to Black (ignoring time scale in case the game is currently paused)
        LeanTween.cancel(transitionCanvasGroup.gameObject);
        LeanTween.alphaCanvas(transitionCanvasGroup, 1f, fadeDuration).setIgnoreTimeScale(true);

        yield return new WaitForSecondsRealtime(fadeDuration);

        // 3. Start asynchronously loading the scene
        AsyncOperation asyncLoad = !string.IsNullOrEmpty(sceneName)
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(sceneIndex);

        // Wait until Unity finishes loading the scene into memory
        while (asyncLoad != null && !asyncLoad.isDone)
        {
            yield return null;
        }

        // 4. Fade back to clear
        LeanTween.alphaCanvas(transitionCanvasGroup, 0f, fadeDuration).setIgnoreTimeScale(true);

        yield return new WaitForSecondsRealtime(fadeDuration);

        // 5. Cleanup
        transitionCanvasGroup.blocksRaycasts = false;
        transitionCanvasGroup.gameObject.SetActive(false);
        isTransitioning = false;
    }
}