using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject settingsUIPanel;

    public void Play()
    {
        SceneManager.LoadScene(1);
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
