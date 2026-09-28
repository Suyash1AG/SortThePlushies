using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerAbilities : MonoBehaviour
{
    [Header("Ability 1: Pied Piper")]
    [SerializeField] private float piperCooldown = 10f;
    [SerializeField] private float piperDuration = 4f;
    private bool isPiperOnCooldown = false;

    [Header("Ability 2: Magnet")]
    [SerializeField] private float magnetCooldown = 8f;
    [SerializeField] private float magnetPullSpeed = 0.15f;
    private bool isMagnetOnCooldown = false;

    [Header("Ability 3: Sticky Tape")]
    [SerializeField] private float tapeCooldown = 7f;
    [SerializeField] private float tapeRadius = 2f;
    [SerializeField] private int tapeMaxItems = 5;
    [SerializeField] private float tapeShootDuration = 0.15f;
    [SerializeField] private float tapePullDuration = 0.25f;
    private bool isTapeOnCooldown = false;

    [Header("Tape Visuals")]
    [SerializeField] private LineRenderer tapeLine;
    [SerializeField] private Transform leftHandPoint;

    [Header("Ability 4: Scanner")]
    public float scannerCooldown = 12f;
    public float scannerDuration = 5f;
    private bool isScannerOnCooldown = false;

    [Header("Ability Audio")]
    [SerializeField] private AudioClip piperSongClip;
    [SerializeField] private AudioClip magnetHumClip;
    [SerializeField] private AudioClip tapeShootClip;
    [SerializeField] private AudioClip tapePullClip;
    [SerializeField] private AudioClip scannerPingClip;

    private InputManager inputManager;
    private PlayerInventory inventory;

    // Cached WaitForSeconds to prevent memory allocation during runtime
    private WaitForSeconds waitForPiperDuration;
    private WaitForSeconds waitForPiperCooldown;

    private WaitForSeconds waitForMagnetPullSpeed;
    private WaitForSeconds waitForMagnetCooldown;

    private WaitForSeconds waitForTapeShootDuration;
    private WaitForSeconds waitForTapePullDuration;
    private WaitForSeconds waitForTapeCooldown;

    private WaitForSeconds waitForScannerDuration;
    private WaitForSeconds waitForScannerCooldown;

    private void Awake()
    {
        // Cache all durations and cooldown calculations once at startup
        waitForPiperDuration = new WaitForSeconds(piperDuration);
        waitForPiperCooldown = new WaitForSeconds(piperCooldown - piperDuration);

        waitForMagnetPullSpeed = new WaitForSeconds(magnetPullSpeed);
        waitForMagnetCooldown = new WaitForSeconds(magnetCooldown);

        waitForTapeShootDuration = new WaitForSeconds(tapeShootDuration);
        waitForTapePullDuration = new WaitForSeconds(tapePullDuration);
        waitForTapeCooldown = new WaitForSeconds(tapeCooldown - (tapeShootDuration + tapePullDuration));

        waitForScannerDuration = new WaitForSeconds(scannerDuration);
        waitForScannerCooldown = new WaitForSeconds(scannerCooldown - scannerDuration);
    }

    private void Start()
    {
        inputManager = GetComponent<InputManager>();
        inventory = GetComponent<PlayerInventory>();

        if (inputManager != null)
        {
            inputManager.OnAbility1Pressed += TryUsePiedPiper;
            inputManager.OnAbility2Pressed += TryUseMagnet;
            inputManager.OnAbility3Pressed += TryUseStickyTape;
            inputManager.OnAbility4Pressed += TryUseScanner;
        }
    }

    private void OnDestroy()
    {
        if (inputManager != null)
        {
            inputManager.OnAbility1Pressed -= TryUsePiedPiper;
            inputManager.OnAbility2Pressed -= TryUseMagnet;
            inputManager.OnAbility3Pressed -= TryUseStickyTape;
            inputManager.OnAbility4Pressed -= TryUseScanner;
        }
    }

    private void TryUsePiedPiper()
    {
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasPiedPiper) return;
        if (isPiperOnCooldown) return;

        if (inventory.heldItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Hold a plushie to play a tune!</color>");
            return;
        }

        ItemType searchType = inventory.heldItems[inventory.ActiveIndex].data.itemType;
        List<InteractableItem> affectedItems = new List<InteractableItem>();

        foreach (InteractableItem groundItem in GameManager.Instance.groundItems)
        {
            if (groundItem != null && groundItem.data.itemType == searchType && groundItem.currentState == ItemState.OnGround)
            {
                affectedItems.Add(groundItem);
            }
        }

        if (affectedItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>No matching items around!</color>");
            return;
        }

        StartCoroutine(PiedPiperRoutine(affectedItems));
    }

    private IEnumerator PiedPiperRoutine(List<InteractableItem> affectedItems)
    {
        isPiperOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(1, piperCooldown);

        if (AudioManager.Instance != null && piperSongClip != null)
            AudioManager.Instance.PlayPlayerSFX(piperSongClip, 1f);

        foreach (InteractableItem item in affectedItems)
        {
            item.StartPiedPiperHover();
        }

        yield return waitForPiperDuration;

        foreach (InteractableItem item in affectedItems)
        {
            if (item != null) item.ResetVisuals();
        }

        yield return waitForPiperCooldown;
        isPiperOnCooldown = false;
    }

    private void TryUseMagnet()
    {
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasMagnet) return;
        if (isMagnetOnCooldown) return;

        if (inventory.heldItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Hold a plushie to match its type!</color>");
            return;
        }

        int availableSpace = inventory.maxCapacity - inventory.heldItems.Count;
        if (availableSpace <= 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Inventory Full!</color>");
            return;
        }

        ItemType targetType = inventory.heldItems[inventory.ActiveIndex].data.itemType;
        List<InteractableItem> validItems = new List<InteractableItem>();

        foreach (InteractableItem item in GameManager.Instance.groundItems)
        {
            if (item != null && item.currentState == ItemState.OnGround && item.data.itemType == targetType)
            {
                validItems.Add(item);
            }
        }

        if (validItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>No matching items to pull!</color>");
            return;
        }

        StartCoroutine(MagnetRoutine(availableSpace, validItems));
    }

    private IEnumerator MagnetRoutine(int maxToPull, List<InteractableItem> validItems)
    {
        isMagnetOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(2, magnetCooldown);

        if (AudioManager.Instance != null && magnetHumClip != null)
            AudioManager.Instance.PlayPlayerSFX(magnetHumClip, 0.8f);

        validItems.Sort((a, b) =>
            Vector3.Distance(transform.position, a.transform.position)
            .CompareTo(Vector3.Distance(transform.position, b.transform.position))
        );

        int itemsPulled = 0;

        foreach (InteractableItem item in validItems)
        {
            if (itemsPulled >= maxToPull) break;

            item.UpdatePhysics(ItemState.InHand);

            Collider col = item.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            LeanTween.move(item.gameObject, transform.position + Vector3.up, magnetPullSpeed)
                .setEaseInCubic()
                .setOnComplete(() =>
                {
                    if (col != null) col.enabled = true;
                    inventory.AddItem(item);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayGrabSound();
                });

            itemsPulled++;
            yield return waitForMagnetPullSpeed;
        }

        yield return waitForMagnetCooldown;
        isMagnetOnCooldown = false;
    }

    private void TryUseStickyTape()
    {
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasStickyTape) return;
        if (isTapeOnCooldown) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, 20f))
        {
            List<InteractableItem> validItems = new List<InteractableItem>();
            float sqrRadius = tapeRadius * tapeRadius;

            foreach (InteractableItem item in GameManager.Instance.groundItems)
            {
                if (item != null && item.currentState == ItemState.OnGround)
                {
                    if ((item.transform.position - hit.point).sqrMagnitude <= sqrRadius)
                    {
                        validItems.Add(item);
                    }
                }
            }

            if (validItems.Count == 0)
            {
                if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>No items in range!</color>");
                return;
            }

            StartCoroutine(StickyTapeRoutine(hit.point, validItems));
        }
    }

    private IEnumerator StickyTapeRoutine(Vector3 hitPoint, List<InteractableItem> validItems)
    {
        isTapeOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(3, tapeCooldown);

        if (AudioManager.Instance != null && tapeShootClip != null)
            AudioManager.Instance.PlayPlayerSFX(tapeShootClip, 1f, Random.Range(0.9f, 1.1f));

        validItems.Sort((a, b) =>
            (a.transform.position - hitPoint).sqrMagnitude
            .CompareTo((b.transform.position - hitPoint).sqrMagnitude)
        );

        Camera cam = Camera.main;
        Vector3 dropPoint = cam.transform.position + (cam.transform.forward * 1.5f);

        if (tapeLine != null && leftHandPoint != null)
        {
            tapeLine.enabled = true;

            LeanTween.value(gameObject, leftHandPoint.position, hitPoint, tapeShootDuration)
                .setOnUpdate((Vector3 val) =>
                {
                    tapeLine.SetPosition(0, leftHandPoint.position);
                    tapeLine.SetPosition(1, val);
                });

            yield return waitForTapeShootDuration;

            if (AudioManager.Instance != null && tapePullClip != null)
                AudioManager.Instance.PlayPlayerSFX(tapePullClip, 1f, Random.Range(0.9f, 1.1f));

            int itemsPulled = 0;
            foreach (InteractableItem item in validItems)
            {
                if (itemsPulled >= tapeMaxItems) break;

                item.UpdatePhysics(ItemState.InHand);

                Vector3 randomOffset = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0f, 0.5f), Random.Range(-0.4f, 0.4f));
                Vector3 itemDropPoint = dropPoint + randomOffset;

                LeanTween.move(item.gameObject, itemDropPoint, tapePullDuration)
                    .setOnComplete(() =>
                    {
                        item.UpdatePhysics(ItemState.OnGround);
                        Rigidbody rb = item.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                            rb.AddForce(randomOffset.normalized * 0.5f, ForceMode.Impulse);
                        }
                    });

                itemsPulled++;
            }

            LeanTween.value(gameObject, hitPoint, dropPoint, tapePullDuration)
                .setOnUpdate((Vector3 val) =>
                {
                    tapeLine.SetPosition(0, leftHandPoint.position);
                    tapeLine.SetPosition(1, val);
                })
                .setOnComplete(() => tapeLine.enabled = false);

            yield return waitForTapePullDuration;
        }

        yield return waitForTapeCooldown;
        isTapeOnCooldown = false;
    }

    private void TryUseScanner()
    {
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasScanner) return;
        if (isScannerOnCooldown) return;

        if (inventory.heldItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Hold a plushie to scan for its shelf!</color>");
            return;
        }

        ItemType searchType = inventory.heldItems[inventory.ActiveIndex].data.itemType;
        List<ShelfManager> highlightedShelves = new List<ShelfManager>();

        foreach (ShelfManager shelf in GameManager.Instance.allShelves)
        {
            if (shelf != null && shelf.HasAvailableSpace(searchType))
            {
                highlightedShelves.Add(shelf);
            }
        }

        if (highlightedShelves.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>No matching shelves found!</color>");
            return;
        }

        StartCoroutine(ScannerRoutine(highlightedShelves));
    }

    private IEnumerator ScannerRoutine(List<ShelfManager> highlightedShelves)
    {
        isScannerOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(4, scannerCooldown);

        if (AudioManager.Instance != null && scannerPingClip != null) 
            AudioManager.Instance.PlayPlayerSFX(scannerPingClip, 1f);

        // Turn them on using the list we already built!
        foreach (ShelfManager shelf in highlightedShelves)
        {
            if (shelf != null) shelf.StartHighlight();
        }

        yield return waitForScannerDuration;

        // Turn them off
        foreach (ShelfManager shelf in highlightedShelves)
        {
            if (shelf != null) shelf.StopHighlight();
        }

        yield return waitForScannerCooldown;
        isScannerOnCooldown = false;
    }
}