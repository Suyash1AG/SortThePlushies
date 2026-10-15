
using UnityEngine;

public class MainMenuUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject settingsUIPanel;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Play()
    {
        SceneTransitionManager.Instance.LoadSceneAsync(1);
    }

    public void Settings()
    {
        if (!settingsUIPanel.activeSelf) settingsUIPanel.SetActive(true);
        else settingsUIPanel.SetActive(false);
    }

    public void Exit()
    {
        Application.Quit();
    }
}
