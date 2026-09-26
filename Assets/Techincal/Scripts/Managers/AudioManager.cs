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

    [Header("Player Action Audio (2D)")]
    [SerializeField] private AudioClip defaultGrabClip;
    [SerializeField] private AudioClip defaultThrowClip;
    [SerializeField] private AudioClip defaultPlaceClip;

    [Header("Item Audio (3D)")]
    [SerializeField] private AudioClip[] defaultImpactClips;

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
            Destroy(gameObject);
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

        // 2. Setup SFX / UI Pool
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

    public void PlayUI(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        AudioSource source = GetNextSource();
        source.outputAudioMixerGroup = uiGroup;
        source.spatialBlend = 0f; // 2D (Not spatialized)
        source.pitch = 1f;
        source.volume = volume;

        source.clip = clip;
        source.Play();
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
        if (clip == null) return;

        AudioSource source = GetNextSource();
        source.outputAudioMixerGroup = sfxGroup; // Still routes to SFX volume slider
        source.spatialBlend = 0f; // 0 = 2D Sound (Plays directly in the ear)
        source.pitch = pitch;
        source.volume = volume;
        source.clip = clip;
        source.Play();
    }

    public void PlayGrabSound() => PlayPlayerSFX(defaultGrabClip, 1f, Random.Range(0.9f, 1.1f));
    public void PlayThrowSound() => PlayPlayerSFX(defaultThrowClip, 1f, Random.Range(0.9f, 1.1f));
    public void PlayPlaceSound() => PlayPlayerSFX(defaultPlaceClip, 1f, Random.Range(0.9f, 1.1f));

    // --- 3D World Audio ---
    public void PlayItemImpact(Vector3 position, float impactForce)
    {
        if (defaultImpactClips == null || defaultImpactClips.Length == 0) return;

        AudioClip clip = defaultImpactClips[Random.Range(0, defaultImpactClips.Length)];
        float volume = Mathf.Clamp01(impactForce / 20f);

        PlaySFX(clip, position, volume, Random.Range(0.8f, 1.2f)); // PlaySFX handles the 3D spatialization
    }
}