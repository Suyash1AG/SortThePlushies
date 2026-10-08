using System;
using UnityEngine;

public class DJTable : MonoBehaviour, IInteractable
{
    private static readonly int PlayingStateHash = Animator.StringToHash("PlayingState");
    private static readonly int StaticStateHash = Animator.StringToHash("StaticState");
    [SerializeField] private Animator animator;

    private bool isAnimPlaying = true;

    private void Start()
    {
        if (MusicManager.Instance != null) MusicManager.Instance.OnToggleMusicPause += PauseUnpauseMusic;
    }

    private void PauseUnpauseMusic(bool isPaused)
    {
        if (!isPaused) animator.CrossFade(PlayingStateHash, 0.2f);
        else animator.CrossFade(StaticStateHash, 0.2f);
    }

    public void Interact() => MusicManager.Instance.OpenMenu();

    public string GetInteractionPrompt() => "Use DJ Table";
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
}