
using System.IO;
using UnityEngine;

public class MainMenuUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject settingsUIPanel;
    [SerializeField] private GameObject resetGameConfirmationPanel;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Play() => SceneTransitionManager.Instance.LoadSceneAsync(1);

    public void ResetGame() => resetGameConfirmationPanel.SetActive(true);

    public void ResetGameConfirm(bool confirm)
    {
        if (confirm)
        {
            if (File.Exists(Application.persistentDataPath + "/gamesave.json"))
            {
                File.Delete(Application.persistentDataPath + "/gamesave.json");
                Debug.Log("Save file deleted");
            }
            PlayerPrefs.DeleteKey("TutorialCompleted");
            resetGameConfirmationPanel.SetActive(false);
        }
        else resetGameConfirmationPanel.SetActive(false);
    }

    public void Settings()
    {
        if (!settingsUIPanel.activeSelf) settingsUIPanel.SetActive(true);
        else settingsUIPanel.SetActive(false);
    }

    public void Exit() => Application.Quit();
}
