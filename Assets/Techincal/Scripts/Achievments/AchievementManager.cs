using UnityEngine;
using Steamworks;

public class AchievementManager : MonoBehaviour
{
    [SerializeField] private int maxUpgrades = 28;

    private int totalSorted, catSorted, blackHoleTotal, totalUpgradesOwned;

    private void Start()
    {
        if (PlatformManager.demoBuild) return;

        if (SteamManager.Initialized)
        {
            SteamUserStats.GetStat("STAT_TOTAL_SORTED", out totalSorted);
            SteamUserStats.GetStat("STAT_CAT_SORTED", out catSorted);
            SteamUserStats.GetStat("STAT_BLACK_HOLE", out blackHoleTotal);
            SteamUserStats.GetStat("STAT_UPGRADES", out totalUpgradesOwned);
        }
        else
        {
            totalSorted = PlayerPrefs.GetInt("STAT_TOTAL_SORTED", 0);
            catSorted = PlayerPrefs.GetInt("STAT_CAT_SORTED", 0);
            blackHoleTotal = PlayerPrefs.GetInt("STAT_BLACK_HOLE", 0);
            totalUpgradesOwned = PlayerPrefs.GetInt("STAT_UPGRADES", 0);
        }

        // Batch upload stats safely to Steam every 60 seconds
        InvokeRepeating(nameof(UploadStatsToSteam), 60f, 60f);
    }

    private void OnEnable()
    {
        if (PlatformManager.demoBuild) return;

        GameEvents.OnPlushieSorted += HandlePlushieSorted;
        GameEvents.OnCatDeployed += UnlockPurrfectAssistant;
        GameEvents.OnCatSortedPlushie += HandleCatSorted;
        GameEvents.OnBlackHoleSwallowed += HandleBlackHole;
        GameEvents.OnCustomMusicPlayed += UnlockAudiophile;
        GameEvents.OnEnergyDrinkConsumed += UnlockCaffeineDriven;
        GameEvents.OnMadnessAchieved += CheckMadness;
        GameEvents.OnUpgradePurchased += HandleUpgradePurchased;
    }

    private void OnDisable()
    {
        if (PlatformManager.demoBuild) return;

        GameEvents.OnPlushieSorted -= HandlePlushieSorted;
        GameEvents.OnCatDeployed -= UnlockPurrfectAssistant;
        GameEvents.OnCatSortedPlushie -= HandleCatSorted;
        GameEvents.OnBlackHoleSwallowed -= HandleBlackHole;
        GameEvents.OnCustomMusicPlayed -= UnlockAudiophile;
        GameEvents.OnEnergyDrinkConsumed -= UnlockCaffeineDriven;
        GameEvents.OnMadnessAchieved -= CheckMadness;
        GameEvents.OnUpgradePurchased -= HandleUpgradePurchased;
    }

    private void HandlePlushieSorted(int sorted)
    {
        totalSorted += sorted;
        SaveStatLocally("STAT_TOTAL_SORTED", totalSorted);

        if (totalSorted == 1) Unlock("ACH_FIRST_SHIFT");
        if (totalSorted >= 2000) Unlock("ACH_HALFWAY_THERE");
        if (totalSorted >= 4000) Unlock("ACH_EMPLOYEE_MONTH");
    }

    private void HandleCatSorted()
    {
        catSorted++;
        SaveStatLocally("STAT_CAT_SORTED", catSorted);

        if (catSorted >= 200) Unlock("ACH_GOBLIN_TAMER");
    }

    private void HandleBlackHole()
    {
        blackHoleTotal++;
        SaveStatLocally("STAT_BLACK_HOLE", blackHoleTotal);

        if (blackHoleTotal >= 50) Unlock("ACH_SPAGHETTIFICATION");
    }

    private void HandleUpgradePurchased()
    {
        totalUpgradesOwned++;
        SaveStatLocally("STAT_UPGRADES", totalUpgradesOwned);

        if (totalUpgradesOwned == 1) Unlock("ACH_MORE_STACKED");
        if (totalUpgradesOwned >= maxUpgrades) Unlock("ACH_FULLY_STACKED");
    }

    private void CheckMadness() => Unlock("ACH_MADNESS");
    private void UnlockPurrfectAssistant() => Unlock("ACH_PURRFECT_ASSISTANT");
    private void UnlockAudiophile() => Unlock("ACH_AUDIOPHILE");
    private void UnlockCaffeineDriven() => Unlock("ACH_CAFFEINE_DRIVEN");

    private void SaveStatLocally(string steamStatId, int value)
    {
        PlayerPrefs.SetInt(steamStatId, value); // Updates local memory

        if (SteamManager.Initialized)
        {
            SteamUserStats.SetStat(steamStatId, value); // Updates Steam client memory
        }
    }

    private void Unlock(string steamId)
    {
        Debug.Log($"Triggering Steamworks Achievement: {steamId}");
        if (SteamManager.Initialized)
        {
            SteamUserStats.SetAchievement(steamId);
            SteamUserStats.StoreStats(); // Push immediately for instant UI popup
        }
    }

    private void UploadStatsToSteam()
    {
        PlayerPrefs.Save(); // Batch physical disk save
        if (SteamManager.Initialized)
        {
            SteamUserStats.StoreStats(); // Batch network upload
        }
    }

    private void OnApplicationQuit()
    {
        if (PlatformManager.demoBuild) return;

        UploadStatsToSteam(); // Failsafe to guarantee final states are saved before close
    }
}