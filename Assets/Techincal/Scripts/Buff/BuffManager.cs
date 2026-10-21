using UnityEngine;
using System.Collections;

public class BuffManager : MonoBehaviour
{
    public static BuffManager Instance { get; private set; }

    [Header("Buff Costs")]
    public int catnipCost = 50;
    public int blackHoleCost = 150;
    public int energyDrinkCost = 30;
    public int telekinesisCost = 75;

    [Header("Vending Spawning")]
    [SerializeField] private Transform dispensePoint;
    [SerializeField] private GameObject blackHoleVFX;
    [SerializeField] private GameObject catnipPrefab;
    [SerializeField] private GameObject blackHolePrefab;
    [SerializeField] private GameObject energyPrefab;
    [SerializeField] private GameObject telekinesisPrefab;
    [SerializeField] private AudioClip vendingDispenseClip;

    private PlayerController playerController;
    private PlayerInteraction playerInteraction;
    private CatCompanion catCompanion;

    private GameObject bin;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        playerController = FindAnyObjectByType<PlayerController>();
        playerInteraction = FindAnyObjectByType<PlayerInteraction>();
        catCompanion = FindAnyObjectByType<CatCompanion>(FindObjectsInactive.Include);
    }

    public int GetCost(BuffType type)
    {
        switch (type)
        {
            case BuffType.Catnip: return catnipCost;
            case BuffType.BlackHoleBin: return blackHoleCost;
            case BuffType.EnergyDrink: return energyDrinkCost;
            case BuffType.Telekinesis: return telekinesisCost;
            default: return 9999;
        }
    }

    // Called by your Vending UI Button
    public bool TryPurchase(BuffType type)
    {
        int cost = GetCost(type);
        if (GameManager.Instance.currentCurrency < cost) return false;

        GameManager.Instance.RemoveCurrency(cost);
        DispenseDrink(type);
        return true;
    }

    private void DispenseDrink(BuffType type)
    {
        GameObject prefabToSpawn = null;

        switch (type)
        {
            case BuffType.Catnip: prefabToSpawn = catnipPrefab; break;
            case BuffType.BlackHoleBin: prefabToSpawn = blackHolePrefab; break;
            case BuffType.EnergyDrink: prefabToSpawn = energyPrefab; break;
            case BuffType.Telekinesis: prefabToSpawn = telekinesisPrefab; break;
        }

        if (prefabToSpawn != null && dispensePoint != null)
        {
            Instantiate(prefabToSpawn, dispensePoint.position, dispensePoint.rotation);
            LeanTween.delayedCall(0.75f, () =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(vendingDispenseClip, dispensePoint.position,1f, 1f);
            });
        }
    }

    // Called by the ConsumableBottle when the player clicks it
    public void ActivateBuff(BuffType type)
    {
        if (BuffUIManager.Instance != null) BuffUIManager.Instance.NotifyDrinkConsumed(type);
        switch (type)
        {
            case BuffType.Catnip:
                catCompanion.ApplyCatnip(90f);
                break;
            case BuffType.BlackHoleBin:
                StartCoroutine(SpawnBlackHoleBin(15f));
                break;
            case BuffType.EnergyDrink:
                playerController.ApplyEnergyDrink(60f);
                break;
            case BuffType.Telekinesis:
                playerInteraction.ApplyTelekinesis(60f);
                break;
        }
    }

    private IEnumerator SpawnBlackHoleBin(float duration)
    {
        if (bin != null) Destroy(bin);
        bin = Instantiate(blackHoleVFX, new Vector3(12f, 0.75f, -47.5f), Quaternion.identity);

        yield return new WaitForSeconds(duration);
        Destroy(bin);
    }
}