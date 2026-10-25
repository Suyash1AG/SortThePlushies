using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

public class DJTable : MonoBehaviour, IInteractable
{
    [SerializeField] private Animator animator;
    [SerializeField] private MeshRenderer[] renderers;
    [SerializeField] private SkinnedMeshRenderer[] skinnedRenderers;

    private static readonly int PlayingStateHash = Animator.StringToHash("PlayingState");
    private static readonly int StaticStateHash = Animator.StringToHash("StaticState");

    private int originalLayer;
    private int hoverLayer;

    private void Start()
    {
        if (MusicManager.Instance != null) MusicManager.Instance.OnToggleMusicPause += PauseUnpauseMusic;

        if (renderers != null) originalLayer = renderers[0].gameObject.layer;
        hoverLayer = LayerMask.NameToLayer("HoverOutlinedInteractable");
    }

    private void PauseUnpauseMusic(bool isPaused)
    {
        if (!isPaused) animator.CrossFade(PlayingStateHash, 0.2f);
        else animator.CrossFade(StaticStateHash, 0.2f);
    }

    public void Interact()
    {
        MusicManager.Instance.OpenMenu();
        AudioManager.Instance.PlayUIMenuOpen();
    }

    public string GetInteractionPrompt() => LocalizationSettings.StringDatabase.GetLocalizedString("InteractionPromptsTable", "Prompt_DJ");
    public void OnHoverEnter()
    {
        foreach (var renderer in renderers)
        {
            if (renderer != null && hoverLayer != -1) renderer.gameObject.layer = hoverLayer;  
        }
        foreach (var skinnedRenderer in skinnedRenderers)
        {
            if (skinnedRenderer != null && hoverLayer != -1) skinnedRenderer.gameObject.layer = hoverLayer;  
        }
    }

    public void OnHoverExit()
    {
        foreach (var renderer in renderers)
        {
            if (renderer != null && hoverLayer != -1)
            {
                // Only revert if this specific layer was applied
                if (renderer.gameObject.layer == hoverLayer)
                {
                    renderer.gameObject.layer = originalLayer;
                }
            }
        }
        foreach (var skinnedRenderer in skinnedRenderers)
        {
            if (skinnedRenderer != null && hoverLayer != -1)
            {
                // Only revert if this specific layer was applied
                if (skinnedRenderer.gameObject.layer == hoverLayer)
                {
                    skinnedRenderer.gameObject.layer = originalLayer;
                }
            }
        }
    }
}