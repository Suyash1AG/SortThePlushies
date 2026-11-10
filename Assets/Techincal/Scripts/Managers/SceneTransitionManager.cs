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
    private WaitForSecondsRealtime waitForFadeDuration;
    private WaitForSecondsRealtime waitForTwoSeconds;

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

        waitForFadeDuration = new WaitForSecondsRealtime(fadeDuration);
        waitForTwoSeconds = new WaitForSecondsRealtime(2f);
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

        // 1. Activate canvas and block raycasts
        transitionCanvasGroup.gameObject.SetActive(true);
        transitionCanvasGroup.blocksRaycasts = true;

        // 2. Fade to Black
        LeanTween.cancel(transitionCanvasGroup.gameObject);
        LeanTween.alphaCanvas(transitionCanvasGroup, 1f, fadeDuration).setIgnoreTimeScale(true);

        yield return waitForFadeDuration;

        // 3. Load the empty transit scene to dump old memory
        AsyncOperation asyncLoadEmpty = SceneManager.LoadSceneAsync("LoadingScene");

        // Wait until Unity finishes loading the empty scene
        while (asyncLoadEmpty != null && !asyncLoadEmpty.isDone)
        {
            yield return null;
        }

        // 4. Force heavy garbage collection to free up physical RAM
        System.GC.Collect();
        Resources.UnloadUnusedAssets();
        yield return null; // Give the Garbage Collector a frame to process

        // Give some time to stablize
        yield return waitForTwoSeconds;

        // 5. Start asynchronously loading the ACTUAL target scene
        AsyncOperation asyncLoad = !string.IsNullOrEmpty(sceneName)
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(sceneIndex);

        // Wait until Unity finishes loading the heavy scene into memory
        while (asyncLoad != null && !asyncLoad.isDone)
        {
            yield return null;
        }

        // 6. Fade back to clear
        LeanTween.alphaCanvas(transitionCanvasGroup, 0f, fadeDuration).setIgnoreTimeScale(true);

        yield return waitForFadeDuration;

        // 7. Cleanup
        transitionCanvasGroup.blocksRaycasts = false;
        transitionCanvasGroup.gameObject.SetActive(false);
        isTransitioning = false;
    }
}