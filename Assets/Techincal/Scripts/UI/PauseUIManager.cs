using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject pauseUIPanel;
    [SerializeField] private GameObject settingsUIPanel;

    private void Start()
    {
        // Subscribe to the GameManager's event
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPauseStateChanged += HandlePauseState;
        }

        if (pauseUIPanel != null) pauseUIPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        // Unsubscribe to prevent memory leaks
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPauseStateChanged -= HandlePauseState;
        }
    }

    private void HandlePauseState(bool isPaused)
    {
        if (pauseUIPanel != null) pauseUIPanel.SetActive(isPaused);
    }

    // --- Button Wrappers ---

    public void Resume()
    {
        if (GameManager.Instance != null) GameManager.Instance.ResumeGame(true);
    }

    public void SaveGame()
    {
        SaveManager.Instance.SaveGame();
    }

    public void Settings()
    {
        if(!settingsUIPanel.activeSelf) settingsUIPanel.SetActive(true);
        else settingsUIPanel.SetActive(false);
    }

    public void MainMenu()
    {
        if (GameManager.Instance != null) GameManager.Instance.ResumeGame(true); // Reset timescale first
        SaveManager.Instance.SaveGame();
        SceneTransitionManager.Instance.LoadSceneAsync(0);
    }
}