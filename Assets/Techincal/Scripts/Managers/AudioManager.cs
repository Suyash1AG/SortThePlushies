using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer Groups")]
    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;

    [Header("Pool Settings")]
    [SerializeField] private int sfxPoolSize = 20;

    [Header("Progression Audio")]
    [SerializeField] private AudioClip rowCompleteClip;

    [Header("Player Action Audio (2D)")]
    [SerializeField] private AudioClip grabClip;
    [SerializeField] private AudioClip throwClip;
    [SerializeField] private AudioClip placeClip;
    [SerializeField] private AudioClip consumeClip;

    [Header("Item Audio (3D)")]
    [SerializeField] private AudioClip[] defaultImpactClips;

    [Header("UI Audio")]
    [SerializeField] private AudioClip uiHoverClip;
    [SerializeField] private AudioClip uiClickClip;
    [SerializeField] private AudioClip uiSuccessClip;
    [SerializeField] private AudioClip uiCooldownReadyClip;
    [SerializeField] private AudioClip uiMenuOpenClip;

    private AudioSource uiSource;
    private AudioSource player2DSource;
    private AudioSource bgmSource;
    private Queue<AudioSource> sfxPool = new Queue<AudioSource>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeSystem();
        }
        else
        {
            Destroy(Instance.gameObject);
            Instance = this;
        }
    }

    private void InitializeSystem()
    {
        // 1. Setup Background Music Source (2D)
        GameObject bgmObj = new GameObject("BGM_Source");
        bgmObj.transform.SetParent(transform);
        bgmSource = bgmObj.AddComponent<AudioSource>();
        bgmSource.outputAudioMixerGroup = bgmGroup;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f; 

        // 2. Setup Dedicated UI Source (2D)
        GameObject uiObj = new GameObject("UI_Source");
        uiObj.transform.SetParent(transform);
        uiSource = uiObj.AddComponent<AudioSource>();
        uiSource.outputAudioMixerGroup = uiGroup;
        uiSource.spatialBlend = 0f;

        // 3. Setup Dedicated Player Action Source (2D)
        GameObject playerObj = new GameObject("Player2D_Source");
        playerObj.transform.SetParent(transform);
        player2DSource = playerObj.AddComponent<AudioSource>();
        player2DSource.outputAudioMixerGroup = sfxGroup;
        player2DSource.spatialBlend = 0f;

        // 4. Setup 3D Physics SFX Pool (Only items use this now)
        for (int i = 0; i < sfxPoolSize; i++)
        {
            GameObject sfxObj = new GameObject($"Pooled_AudioSource_{i}");
            sfxObj.transform.SetParent(transform);
            
            AudioSource source = sfxObj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            sfxPool.Enqueue(source);
        }
    }

    // --- Public Audio API ---

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || bgmSource.clip == clip) return;
        bgmSource.clip = clip;
        bgmSource.Play();
    }

    public void PauseMusic() { if (bgmSource != null && bgmSource.isPlaying) bgmSource.Pause(); }
    public void ResumeMusic() { if (bgmSource != null && !bgmSource.isPlaying) bgmSource.UnPause(); }
    public void SeekMusicForward(float seconds)
    {
        if (bgmSource != null && bgmSource.clip != null)
        {
            // Clamp ensures we don't skip past the end of the song
            bgmSource.time = Mathf.Clamp(bgmSource.time + seconds, 0f, bgmSource.clip.length - 0.1f);
        }
    }
    public void SeekMusicBackward(float seconds)
    {
        if (bgmSource != null && bgmSource.clip != null)
        {
            // Clamp ensures we don't skip past the beginning of the song
            bgmSource.time = Mathf.Clamp(bgmSource.time - seconds, 0f, bgmSource.clip.length - 0.1f);
        }
    }
    public void FadeOutMusic(float duration) 
    { 
        if (bgmSource != null && bgmSource.isPlaying)
        {
            LeanTween.value(bgmSource.volume, 0f, duration)
                .setOnUpdate((float val) =>
                {
                    bgmSource.volume = val;
                    if (val == 0) bgmSource.Pause();
                });
        }
    }
    public bool IsMusicPlaying() { return bgmSource != null && bgmSource.isPlaying; }

    public void PlayUI(AudioClip clip, float volume = 1f)
    {
        if (clip == null || uiSource == null) return;
        
        // PlayOneShot allows multiple UI sounds (clicks, hovers, success) to overlap 
        // on this single AudioSource without cutting each other off.
        uiSource.PlayOneShot(clip, volume);
    }

    public void PlaySFX(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;

        AudioSource source = GetNextSource();
        source.outputAudioMixerGroup = sfxGroup;
        source.transform.position = position;

        // 3D Spatial Audio Settings
        source.spatialBlend = 1f;
        source.minDistance = 2f;
        source.maxDistance = 15f;
        source.rolloffMode = AudioRolloffMode.Linear;

        source.pitch = pitch;
        source.volume = volume;
        source.clip = clip;
        source.Play();
    }

    // Pulls the oldest AudioSource from the front of the line, then sends it to the back
    private AudioSource GetNextSource()
    {
        AudioSource source = sfxPool.Dequeue();
        sfxPool.Enqueue(source);
        return source;
    }

    // --- 2D Player Action Audio ---
    public void PlayPlayerSFX(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || player2DSource == null) return;
        
        player2DSource.pitch = pitch;
        player2DSource.PlayOneShot(clip, volume);
    }

    public void PlayGrabSound() => PlayPlayerSFX(grabClip, 1f, Random.Range(0.9f, 1.1f));
    public void PlayThrowSound() => PlayPlayerSFX(throwClip, 1f, Random.Range(0.9f, 1.1f));
    public void PlayPlaceSound(Vector3 position) => PlaySFX(placeClip, position, 1f, Random.Range(0.9f, 1.1f));
    public void PlayRowCompleteSound(Vector3 position) => PlaySFX(rowCompleteClip, position, 1f, 1f);
    public void PlayConsumeSound() => PlayPlayerSFX(consumeClip, 1f, Random.Range(0.9f, 1.1f));

    // --- 3D World Audio ---
    public void PlayItemImpact(Vector3 position, float impactForce)
    {
        if (defaultImpactClips == null || defaultImpactClips.Length == 0) return;

        AudioClip clip = defaultImpactClips[Random.Range(0, defaultImpactClips.Length)];
        float volume = Mathf.Clamp01(impactForce / 20f);

        PlaySFX(clip, position, volume, Random.Range(0.8f, 1.2f)); // PlaySFX handles the 3D spatialization
    }

    // --- UI Audio Helpers ---
    public void PlayUIHover() => PlayUI(uiHoverClip, 0.5f); // Slightly quieter for hovers
    public void PlayUIClick() => PlayUI(uiClickClip, 0.8f);
    public void PlayUISuccess() => PlayUI(uiSuccessClip, 1f);
    public void PlayUICooldownReady() => PlayUI(uiCooldownReadyClip, 0.7f); // Slightly softer than a click
    public void PlayUIMenuOpen() => PlayUI(uiMenuOpenClip, 0.8f);
}