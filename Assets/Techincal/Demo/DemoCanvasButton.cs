using UnityEngine;

public class WhishlistOnSteamButton : MonoBehaviour
{
    private void Start()
    {
        if (PlatformManager.fullGameBuild) gameObject.SetActive(false);
    }

    public void Wishlist()
    {
        Application.OpenURL("https://store.steampowered.com/app/5441030/Sort_The_Plushie_Store");
    }

    public void Exit()
    {
        SceneTransitionManager.Instance.LoadSceneAsync(0);
    }
}
