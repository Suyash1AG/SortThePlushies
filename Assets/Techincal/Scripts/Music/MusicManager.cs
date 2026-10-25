using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;
using System;

[System.Serializable]
public class SavedMusicData
{
    public List<string> customPaths = new List<string>();
}

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject musicPanel;
    [SerializeField] private Image playPauseButtonImage;
    [SerializeField] private Sprite playImage, pauseImage;

    [Header("Playlist UI")]
    [SerializeField] private Transform playlistContent; // The 'Content' object of your Scroll View
    [SerializeField] private GameObject trackItemPrefab; // The button prefab for each song
    [SerializeField] private Color activeTrackColor = new Color(0.4f, 0.8f, 0.4f, 1f); // Soft Green
    [SerializeField] private Color inactiveTrackColor = Color.white;

    [Header("Built-In Tracks")]
    [SerializeField] private List<AudioClip> defaultTracks;

    private List<string> customTrackPaths = new List<string>();
    private List<TextMeshProUGUI> trackUIElements = new List<TextMeshProUGUI>();
    private int currentTrackIndex = 0;
    public bool IsMenuOpen { get; private set; } = false;

    public Action<bool> OnToggleMusicPause;
    public Action OnMenuOpen;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        musicPanel.SetActive(false);
        LoadCustomPaths();
        LoadCurrentTrackIndex(); // Load the saved index before generating UI

        RefreshPlaylistUI();

        int totalTracks = defaultTracks.Count + customTrackPaths.Count;
        if (totalTracks > 0)
        {
            // Safety check in case a saved custom track was deleted
            if (currentTrackIndex >= totalTracks || currentTrackIndex < 0)
            {
                currentTrackIndex = 0;
            }
            PlayTrack(currentTrackIndex);
        }
    }

    // --- MENU NAVIGATION ---

    public void OpenMenu()
    {
        IsMenuOpen = true;
        musicPanel.SetActive(true);
        RefreshPlaybackUI();

        // Scroll the view to the currently playing track
        UpdatePlaylistHighlight();

        if (GameManager.Instance != null) GameManager.Instance.PauseGame(false);
        OnMenuOpen?.Invoke();
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        musicPanel.SetActive(false);

        if (GameManager.Instance != null) GameManager.Instance.ResumeGame(false);
    }

    // --- PLAYLIST UI GENERATION ---

    private void RefreshPlaylistUI()
    {
        // 1. Clear out any old UI items
        foreach (Transform child in playlistContent)
        {
            Destroy(child.gameObject);
        }
        trackUIElements.Clear();

        // 2. Generate Built-in Tracks
        if (defaultTracks != null)
        {
            for (int i = 0; i < defaultTracks.Count; i++)
            {
                if (defaultTracks[i] == null) continue; // Skips empty inspector slots

                int index = i;
                CreateTrackItem(defaultTracks[i].name, index);
            }
        }

        // 3. Generate Custom Tracks
        if (customTrackPaths != null)
        {
            for (int i = 0; i < customTrackPaths.Count; i++)
            {
                int index = defaultTracks.Count + i;
                string trackName = Path.GetFileNameWithoutExtension(customTrackPaths[i]);
                CreateTrackItem(trackName, index);
            }
        }

        UpdatePlaylistHighlight();
    }

    private void CreateTrackItem(string trackName, int trackIndex)
    {
        GameObject newObj = Instantiate(trackItemPrefab, playlistContent);

        TextMeshProUGUI txt = newObj.GetComponentInChildren<TextMeshProUGUI>();
        txt.text = trackName;
        trackUIElements.Add(txt);

        // Assign the click event so clicking the name plays the song
        Button btn = newObj.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(() => PlayTrack(trackIndex));
        }
    }

    private void UpdatePlaylistHighlight()
    {
        for (int i = 0; i < trackUIElements.Count; i++)
        {
            if (i == currentTrackIndex)
            {
                trackUIElements[i].color = activeTrackColor;
                trackUIElements[i].fontStyle = FontStyles.Bold;
            }
            else
            {
                trackUIElements[i].color = inactiveTrackColor;
                trackUIElements[i].fontStyle = FontStyles.Normal;
            }
        }
    }

    // --- PLAYBACK CONTROLS ---

    public void TogglePlayPause()
    {
        if (AudioManager.Instance.IsMusicPlaying())
        {
            AudioManager.Instance.PauseMusic();
            OnToggleMusicPause?.Invoke(true);
        }
        else
        {
            AudioManager.Instance.ResumeMusic();
            OnToggleMusicPause?.Invoke(false);
        }
        RefreshPlaybackUI();
    }

    public void ForwardTrackBy15Sec()
    {
        // Skip Forward 15 Seconds
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SeekMusicForward(15f);
        }
    }

    public void BackwardTrackBy15Sec()
    {
        // Skip Backward 15 Seconds
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SeekMusicBackward(15f);
        }
    }

    private void PlayTrack(int index)
    {
        currentTrackIndex = index;
        SaveCurrentTrackIndex(); // Add this line
        UpdatePlaylistHighlight();

        if (index < defaultTracks.Count)
        {
            AudioManager.Instance.PlayMusic(defaultTracks[index]);
            RefreshPlaybackUI();
        }
        else
        {
            int customIndex = index - defaultTracks.Count;
            StartCoroutine(LoadAndPlayCustomAudio(customTrackPaths[customIndex], customIndex));
        }

        OnToggleMusicPause?.Invoke(false);
    }

    // --- CUSTOM MUSIC LOADING ---

    public void OpenNativeFileBrowser()
    {
        // 1. Define the filter (Windows expects a very specific format separated by null terminators \0)
        string filter = "Audio Files (*.mp3, *.wav, *.ogg)\0*.mp3;*.wav;*.ogg\0\0";

        // 2. Open the Native Windows Dialog
        string selectedPath = NativeFileBrowser.OpenSingleFile("Select Custom Music", UnityEngine.Application.dataPath, filter);

        // 3. Process the result
        if (!string.IsNullOrEmpty(selectedPath))
        {
            if (File.Exists(selectedPath) && !customTrackPaths.Contains(selectedPath))
            {
                customTrackPaths.Add(selectedPath);
                SaveCustomPaths();

                RefreshPlaylistUI();
                PlayTrack(defaultTracks.Count + customTrackPaths.Count - 1);
                GameEvents.OnCustomMusicPlayed?.Invoke();
            }
            else if (customTrackPaths.Contains(selectedPath))
            {
                // Song already exists in playlist, just play it
                PlayTrack(defaultTracks.Count + customTrackPaths.IndexOf(selectedPath));
            }
        }
    }

    private IEnumerator LoadAndPlayCustomAudio(string path, int customIndex)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning("Local file missing: " + path);
            customTrackPaths.RemoveAt(customIndex);
            SaveCustomPaths();
            RefreshPlaylistUI(); // Rebuild the list without the deleted song

            // Play next track
            currentTrackIndex++;
            int totalTracks = defaultTracks.Count + customTrackPaths.Count;
            if (currentTrackIndex >= totalTracks) currentTrackIndex = 0;
            PlayTrack(currentTrackIndex);
            yield break;
        }

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file:///" + path, AudioType.UNKNOWN))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                clip.name = Path.GetFileNameWithoutExtension(path);
                AudioManager.Instance.PlayMusic(clip);
                RefreshPlaybackUI();
            }
        }
    }

    // --- SAVING & UI ---

    private void RefreshPlaybackUI()
    {
        if (playPauseButtonImage != null)
        {
            playPauseButtonImage.sprite = AudioManager.Instance.IsMusicPlaying() ? pauseImage : playImage;
        }
    }

    private void SaveCustomPaths()
    {
        PlayerPrefs.SetString("CustomPlaylist", JsonUtility.ToJson(new SavedMusicData { customPaths = this.customTrackPaths }));
        PlayerPrefs.Save();
    }

    private void LoadCustomPaths()
    {
        if (PlayerPrefs.HasKey("CustomPlaylist"))
        {
            SavedMusicData data = JsonUtility.FromJson<SavedMusicData>(PlayerPrefs.GetString("CustomPlaylist"));
            if (data?.customPaths != null) customTrackPaths = data.customPaths;
        }
    }

    private void SaveCurrentTrackIndex()
    {
        PlayerPrefs.SetInt("LastPlayedTrackIndex", currentTrackIndex);
        PlayerPrefs.Save();
    }

    private void LoadCurrentTrackIndex()
    {
        currentTrackIndex = PlayerPrefs.GetInt("LastPlayedTrackIndex", 0);
    }
}