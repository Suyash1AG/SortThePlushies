using System.Collections;
using UnityEngine;
using UnityEngine.Localization.Settings;

public class LanguageInitializer : MonoBehaviour
{
    private IEnumerator Start()
    {
        // 1. Wait for the localization system to fully initialize
        yield return LocalizationSettings.InitializationOperation;

        // 2. Load the saved language preference (replace "LanguagePref" with your actual PlayerPrefs key)
        // If no preference is saved yet, it falls back to a default index
        int savedLocaleIndex = PlayerPrefs.GetInt("LanguageIndex", GetSteamLanguageIndex());

        // 3. Apply the saved locale immediately
        LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[savedLocaleIndex];
    }

    private int GetSteamLanguageIndex()
    {
        // Fallback to 0 if playing outside of Steam (e.g., Unity Editor)
        if (!SteamManager.Initialized) return 0;

        string steamLang = Steamworks.SteamApps.GetCurrentGameLanguage();
        string targetCode = "en"; // Default

        switch (steamLang)
        {
            case "french": targetCode = "fr"; break;
            case "italian": targetCode = "it"; break;
            case "german": targetCode = "de"; break;
            case "spanish": targetCode = "es-ES"; break;
            case "bulgarian": targetCode = "bg"; break;
            case "dutch": targetCode = "nl"; break;
            case "indonesian": targetCode = "id"; break;
            case "japanese": targetCode = "ja"; break;
            case "koreana": targetCode = "ko"; break;
            case "polish": targetCode = "pl"; break;
            case "portuguese": targetCode = "pt-PT"; break;
            case "russian": targetCode = "ru"; break;
            case "schinese": targetCode = "zh-CN"; break;
            case "turkish": targetCode = "tr"; break;
            case "brazilian": targetCode = "pt-BR"; break;
        }

        var locales = LocalizationSettings.AvailableLocales.Locales;
        for (int i = 0; i < locales.Count; i++)
        {
            // Matches the Steam target code against Unity's ISO code list
            if (locales[i].Identifier.Code == targetCode) return i;
        }

        return 0; // Final fallback if code isn't found
    }
}