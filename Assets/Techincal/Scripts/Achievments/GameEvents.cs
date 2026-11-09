using System;

public static class GameEvents
{
    public static Action<int> OnPlushieSorted;
    public static Action OnCatDeployed;
    public static Action OnCatSortedPlushie;
    public static Action OnBlackHoleSwallowed;
    public static Action OnCustomMusicPlayed;
    public static Action OnEnergyDrinkConsumed;
    public static Action OnMadnessAchieved; // Still needs the active count
    public static Action OnUpgradePurchased;
}