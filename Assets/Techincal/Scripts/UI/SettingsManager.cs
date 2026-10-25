using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.Localization.Settings;

public class SettingsManager : MonoBehaviour
{
    [Header("Main UI")]
    [SerializeField] private GameObject[] tabPanels; // 0=Gameplay, 1=Audio, 2=Controls, 3=Graphics

    [Header("Gameplay UI")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Toggle sprintToggleUI; // Checked = Toggle, Unchecked = Hold
    [SerializeField] private Toggle crouchToggleUI; // Checked = Toggle, Unchecked = Hold
    [SerializeField] private Toggle InvertXToggleUI; // Checked = Invert, Unchecked = Normal
    [SerializeField] private Toggle InvertYToggleUI; // Checked = Invert, Unchecked = Normal
    [SerializeField] private TMP_Dropdown languageDropdown;

    [Header("Audio UI")]
    [SerializeField] private AudioMixer mainMixer;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider envSlider;
    [SerializeField] private Slider uiSlider;
    [SerializeField] private Slider musicSlider;

    [Header("Graphics UI")]
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle vsyncToggle;

    private Resolution[] resolutions;

    // Audio Tick Variables
    private bool isLoadingSettings = false;
    private float lastTickTime;

    private void Awake()
    {
        InitializeResolutionDropdown();
        InitializeLanguageDropdown();
    }

    private void Start()
    {
        // Subscribe the sliders to the tick method via code so you don't have to do it in the Inspector
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(PlaySliderTick);
        if (masterSlider != null) masterSlider.onValueChanged.AddListener(PlaySliderTick);
        if (envSlider != null) envSlider.onValueChanged.AddListener(PlaySliderTick);
        if (uiSlider != null) uiSlider.onValueChanged.AddListener(PlaySliderTick);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(PlaySliderTick);
    }

    private void OnEnable()
    {
        LoadSettings();
        SwitchTab(0); // Default to Gameplay tab
    }

    // --- Window & Tab Navigation --- 

    public void ApplySettings()
    {
        SaveSettings();
    }

    public void SwitchTab(int tabIndex)
    {
        for (int i = 0; i < tabPanels.Length; i++)
        {
            if (tabPanels[i] != null) tabPanels[i].SetActive(i == tabIndex);
        }
    }

    // --- Audio Slider Feedback ---
    private void PlaySliderTick(float value)
    {
        // Don't play while the menu is just booting up
        if (isLoadingSettings) return;

        // Throttle the tick to a maximum of every 0.05 seconds to prevent audio machine-gunning
        if (Time.unscaledTime > lastTickTime + 0.05f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            lastTickTime = Time.unscaledTime;
        }
    }

    // --- Initialization ---

    private void InitializeLanguageDropdown()
    {
        if (languageDropdown == null) return;

        languageDropdown.ClearOptions();
        List<string> options = new List<string>();
        int currentLanguageIndex = 0;

        var locales = LocalizationSettings.AvailableLocales.Locales;
        for (int i = 0; i < locales.Count; i++)
        {
            // Extracts the display name of the language
            options.Add(locales[i].Identifier.CultureInfo != null ? locales[i].Identifier.CultureInfo.NativeName : locales[i].name);

            if (LocalizationSettings.SelectedLocale == locales[i])
            {
                currentLanguageIndex = i;
            }
        }

        languageDropdown.AddOptions(options);

        // Set the initial value without triggering the onValueChanged event
        languageDropdown.SetValueWithoutNotify(currentLanguageIndex);
    }

    private void InitializeResolutionDropdown()
    {
        if (resolutionDropdown == null) return;

        resolutions = Screen.resolutions;
        resolutionDropdown.ClearOptions();

        List<string> options = new List<string>();
        int currentResIndex = 0;

        for (int i = 0; i < resolutions.Length; i++)
        {
            options.Add($"{resolutions[i].width} x {resolutions[i].height}");

            if (resolutions[i].width == Screen.currentResolution.width &&
                resolutions[i].height == Screen.currentResolution.height)
            {
                currentResIndex = i;
            }
        }

        resolutionDropdown.AddOptions(options);
        resolutionDropdown.value = currentResIndex;
        resolutionDropdown.RefreshShownValue();
    }

    // --- Data Management (Save/Load) ---

    private void SetLanguage(int index)
    {
        LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[index];
    }

    private void LoadSettings()
    {
        isLoadingSettings = true; // Mute slider ticks while setting values

        // Load Audio (Default to 1 for max volume)
        float masterVol = PlayerPrefs.GetFloat("MasterVol", 1f);
        float envVol = PlayerPrefs.GetFloat("EnvVol", 1f);
        float uiVol = PlayerPrefs.GetFloat("UIVol", 1f);
        float musicVol = PlayerPrefs.GetFloat("MusicVol", 1f);

        // Load Graphics
        int qualIndex = PlayerPrefs.GetInt("QualityLevel", QualitySettings.GetQualityLevel());
        int isFullscreen = PlayerPrefs.GetInt("Fullscreen", Screen.fullScreen ? 1 : 0);
        int isVsync = PlayerPrefs.GetInt("VSync", QualitySettings.vSyncCount > 0 ? 1 : 0);
        int resIndex = PlayerPrefs.GetInt("ResolutionIndex", resolutionDropdown != null ? resolutionDropdown.value : 0);

        // Update UI to match loaded logic
        if (sensitivitySlider != null) sensitivitySlider.value = PlayerPrefs.GetFloat("LookSensitivity", 0.15f);
        if (sprintToggleUI != null) sprintToggleUI.isOn = PlayerPrefs.GetInt("IsSprintHold", 1) == 0;
        if (crouchToggleUI != null) crouchToggleUI.isOn = PlayerPrefs.GetInt("IsCrouchHold", 1) == 0;
        if (InvertXToggleUI != null) InvertXToggleUI.isOn = PlayerPrefs.GetInt("XInvert", 1) == -1;
        if (InvertYToggleUI != null) InvertYToggleUI.isOn = PlayerPrefs.GetInt("YInvert", 1) == -1;

        if (masterSlider != null) masterSlider.value = masterVol;
        if (envSlider != null) envSlider.value = envVol;
        if (uiSlider != null) uiSlider.value = uiVol;
        if (musicSlider != null) musicSlider.value = musicVol;

        if (qualityDropdown != null) qualityDropdown.value = qualIndex;
        if (fullscreenToggle != null) fullscreenToggle.isOn = isFullscreen == 1;
        if (vsyncToggle != null) vsyncToggle.isOn = isVsync == 1;
        if (resolutionDropdown != null) resolutionDropdown.value = resIndex;

        int langIndex = PlayerPrefs.GetInt("LanguageIndex", 0);
        if (languageDropdown != null)
        {
            languageDropdown.SetValueWithoutNotify(langIndex);
            SetLanguage(langIndex);
        }

        ApplyAudio(masterVol, envVol, uiVol, musicVol);
        ApplyGraphics(qualIndex, isFullscreen == 1, isVsync == 1, resIndex);

        isLoadingSettings = false; // Turn ticks back on
    }

    private void SaveSettings()
    {
        float masterVol = masterSlider != null ? masterSlider.value : 1f;
        float envVol = envSlider != null ? envSlider.value : 1f;
        float uiVol = uiSlider != null ? uiSlider.value : 1f;
        float musicVol = musicSlider != null ? musicSlider.value : 1f;

        int qualIndex = qualityDropdown != null ? qualityDropdown.value : QualitySettings.GetQualityLevel();
        bool isFullscreen = fullscreenToggle != null ? fullscreenToggle.isOn : Screen.fullScreen;
        bool isVsync = vsyncToggle != null ? vsyncToggle.isOn : QualitySettings.vSyncCount > 0;
        int resIndex = resolutionDropdown != null ? resolutionDropdown.value : 0;

        // 1. Set Quality Level
        QualitySettings.SetQualityLevel(qualIndex);

        // 2. Set VSync (0 = Off, 1 = On)
        QualitySettings.vSyncCount = isVsync ? 1 : 0;

        // 3. Set Resolution and Fullscreen
        if (resolutions != null && resIndex >= 0 && resIndex < resolutions.Length)
        {
            Resolution selectedRes = resolutions[resIndex];
            Screen.SetResolution(selectedRes.width, selectedRes.height, isFullscreen);
        }
        else Screen.fullScreen = isFullscreen;

        // Save Gameplay & Audio
        PlayerPrefs.SetFloat("LookSensitivity", sensitivitySlider.value);
        PlayerPrefs.SetInt("IsSprintHold", sprintToggleUI.isOn ? 0 : 1);
        PlayerPrefs.SetInt("IsCrouchHold", crouchToggleUI.isOn ? 0 : 1);
        PlayerPrefs.SetInt("XInvert", InvertXToggleUI.isOn ? -1 : 1);
        PlayerPrefs.SetInt("YInvert", InvertYToggleUI.isOn ? -1 : 1);
        

        PlayerPrefs.SetFloat("MasterVol", masterVol);
        PlayerPrefs.SetFloat("EnvVol", envVol);
        PlayerPrefs.SetFloat("UIVol", uiVol);
        PlayerPrefs.SetFloat("MusicVol", musicVol);

        // Save Graphics
        PlayerPrefs.SetInt("QualityLevel", qualIndex);
        PlayerPrefs.SetInt("Fullscreen", isFullscreen ? 1 : 0);
        PlayerPrefs.SetInt("VSync", isVsync ? 1 : 0);
        PlayerPrefs.SetInt("ResolutionIndex", resIndex);

        // Save Languages
        int langIndex = languageDropdown != null ? languageDropdown.value : 0;
        SetLanguage(langIndex);
        PlayerPrefs.SetInt("LanguageIndex", langIndex);

        PlayerPrefs.Save();

        ApplyAudio(masterVol, envVol, uiVol, musicVol);
        ApplyGraphics(qualIndex, isFullscreen, isVsync, resIndex);

        GameManager.Instance?.playerController.UpdateSensitivity(sensitivitySlider.value);
    }

    private void ApplyAudio(float master, float env, float ui, float music)
    {
        if (mainMixer == null) return;

        // Convert linear slider values to logarithmic decibels.
        // We use Mathf.Max(0.0001f) because Log10(0) is -Infinity, which breaks the mixer.
        mainMixer.SetFloat("MasterVol", Mathf.Log10(Mathf.Max(0.0001f, master)) * 20f);
        mainMixer.SetFloat("EnvVol", Mathf.Log10(Mathf.Max(0.0001f, env)) * 20f);
        mainMixer.SetFloat("UIVol", Mathf.Log10(Mathf.Max(0.0001f, ui)) * 20f);
        mainMixer.SetFloat("MusicVol", Mathf.Log10(Mathf.Max(0.0001f, music)) * 20f);
    }

    private void ApplyGraphics(int qualityIndex, bool isFullscreen, bool isVsync, int resIndex)
    {
        QualitySettings.SetQualityLevel(qualityIndex);
        QualitySettings.vSyncCount = isVsync ? 1 : 0;

        if (resolutions != null && resIndex >= 0 && resIndex < resolutions.Length)
        {
            Screen.SetResolution(resolutions[resIndex].width, resolutions[resIndex].height, isFullscreen);
        }
        else
        {
            Screen.fullScreen = isFullscreen;
        }
    }
}