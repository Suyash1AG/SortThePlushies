using UnityEngine;
using System.Collections;
using System.Collections.Generic;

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
        // Check if unlocked (Swap 'hasScanner' with your actual UpgradeManager boolean for Piper!)
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasPiedPiper) return;
        
        if (isPiperOnCooldown) return;

        if (inventory.heldItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Hold a plushie to play a tune!</color>");
            return;
        }

        StartCoroutine(PiedPiperRoutine());
    }

    private IEnumerator PiedPiperRoutine()
    {
        isPiperOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(1, piperCooldown);

        // 1. Identify the search target
        InteractableItem currentItem = inventory.heldItems[inventory.ActiveIndex];
        ItemType searchType = currentItem.data.itemType;

        // Optional: Play your Music Box audio clip here!

        List<InteractableItem> affectedItems = new List<InteractableItem>();

        // 2. Find matches and trigger the hover
        foreach (InteractableItem groundItem in GameManager.Instance.groundItems)
        {
            if (groundItem.data.itemType == searchType && groundItem.currentState == ItemState.OnGround)
            {
                groundItem.StartPiedPiperHover();
                affectedItems.Add(groundItem);
            }
        }

        // 3. Wait for the duration of the song
        yield return waitForPiperDuration;

        // 4. Clean up the hover effects gracefully
        foreach (InteractableItem item in affectedItems)
        {
            if (item != null) item.ResetVisuals();
        }

        // 5. Finish cooldown
        yield return waitForPiperCooldown;
        isPiperOnCooldown = false;
    }

    private void TryUseMagnet()
    {
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasMagnet) return;
        if (isMagnetOnCooldown) return;

        // 1. Guard check: We need an item in hand to know what type to magnetize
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

        StartCoroutine(MagnetRoutine(availableSpace));
    }

    private IEnumerator MagnetRoutine(int maxToPull)
    {
        isMagnetOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(2, magnetCooldown);

        // Define the target type based on the active held item
        ItemType targetType = inventory.heldItems[inventory.ActiveIndex].data.itemType;
        
        List<InteractableItem> validItems = new List<InteractableItem>();
        foreach (InteractableItem item in GameManager.Instance.groundItems)
        {
            // 2. Filter strictly for items that match the targetType
            if (item != null && item.currentState == ItemState.OnGround && item.data.itemType == targetType)
            {
                validItems.Add(item);
            }
        }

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

            // 3. Sequential pulling: Wait for the current item to arrive before starting the next
            yield return waitForMagnetPullSpeed;
        }

        yield return waitForMagnetCooldown;
        isMagnetOnCooldown = false;
    }

    private void TryUseStickyTape()
    {
        // Replace 'hasStickyTape' with your actual UpgradeManager boolean!
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasStickyTape) return;
        if (isTapeOnCooldown) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        // 1. Raycast to find where the player is aiming
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        // Raycast against the environment/floor (You might need to specify your layer mask here)
        if (Physics.Raycast(ray, out RaycastHit hit, 20f))
        {
            StartCoroutine(StickyTapeRoutine(hit.point));
        }
    }

    private IEnumerator StickyTapeRoutine(Vector3 hitPoint)
    {
        isTapeOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(3, tapeCooldown);

        // 1. Find and sort the closest ground items within radius
        List<InteractableItem> validItems = new List<InteractableItem>();
        float sqrRadius = tapeRadius * tapeRadius;

        foreach (InteractableItem item in GameManager.Instance.groundItems)
        {
            if (item != null && item.currentState == ItemState.OnGround)
            {
                if ((item.transform.position - hitPoint).sqrMagnitude <= sqrRadius)
                {
                    validItems.Add(item);
                }
            }
        }

        validItems.Sort((a, b) =>
            (a.transform.position - hitPoint).sqrMagnitude
            .CompareTo((b.transform.position - hitPoint).sqrMagnitude)
        );

        // Flatten the camera's forward direction so the drop distance is always consistent
        Camera cam = Camera.main;
        Vector3 flatCamForward = cam.transform.forward;
        flatCamForward.y = 0;
        flatCamForward.Normalize();

        // Calculate the drop point relative to where the camera is physically pointing
        Vector3 dropPoint = transform.position + (flatCamForward * 1.5f) + (Vector3.up * 1f);

        // 2. PHASE 1: Shoot Tape Out
        if (tapeLine != null && leftHandPoint != null)
        {
            tapeLine.enabled = true;

            LeanTween.value(gameObject, leftHandPoint.position, hitPoint, tapeShootDuration)
                .setOnUpdate((Vector3 val) =>
                {
                    // Update start point dynamically in case player is walking
                    tapeLine.SetPosition(0, leftHandPoint.position);
                    tapeLine.SetPosition(1, val);
                });

            yield return waitForTapeShootDuration;

            // 3. PHASE 2: Retract Tape & Drag Items
            int itemsPulled = 0;
            foreach (InteractableItem item in validItems)
            {
                if (itemsPulled >= tapeMaxItems) break;

                item.UpdatePhysics(ItemState.InHand);

                // Add a small random offset so they don't arrive perfectly inside each other
                Vector3 randomOffset = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0f, 0.5f), Random.Range(-0.4f, 0.4f));
                Vector3 itemDropPoint = dropPoint + randomOffset;

                LeanTween.move(item.gameObject, itemDropPoint, tapePullDuration)
                    .setOnComplete(() =>
                    {
                        item.UpdatePhysics(ItemState.OnGround);
                        Rigidbody rb = item.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            // Kill any weird momentum to stop the bouncing
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;

                            // Apply a very gentle nudge instead of a hard impulse
                            rb.AddForce(randomOffset.normalized * 0.5f, ForceMode.Impulse);
                        }
                    });

                itemsPulled++;
            }

            // Animate the tape retracting with the items
            LeanTween.value(gameObject, hitPoint, dropPoint, tapePullDuration)
                .setOnUpdate((Vector3 val) =>
                {
                    tapeLine.SetPosition(0, leftHandPoint.position);
                    tapeLine.SetPosition(1, val);
                })
                .setOnComplete(() => tapeLine.enabled = false);

            yield return waitForTapePullDuration;
        }

        // 4. Finish Cooldown
        yield return waitForTapeCooldown;
        isTapeOnCooldown = false;
    }

    private void TryUseScanner()
    {
        // Replace 'hasScanner' with your actual UpgradeManager boolean!
        if (UpgradeManager.Instance == null || !UpgradeManager.Instance.hasScanner) return;
        if (isScannerOnCooldown) return;

        if (inventory.heldItems.Count == 0)
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Hold a plushie to scan for its shelf!</color>");
            return;
        }

        StartCoroutine(ScannerRoutine());
    }

    private IEnumerator ScannerRoutine()
    {
        isScannerOnCooldown = true;
        UIManager.Instance?.TriggerCooldown(4, scannerCooldown);

        // 1. Get the type of the currently held item
        ItemType searchType = inventory.heldItems[inventory.ActiveIndex].data.itemType;
        List<ShelfManager> highlightedShelves = new List<ShelfManager>();

        // 2. Scan the global shelf manager list
        foreach (ShelfManager shelf in GameManager.Instance.allShelves)
        {
            if (shelf != null && shelf.CanAcceptItem(searchType))
            {
                shelf.StartHighlight();
                highlightedShelves.Add(shelf);
            }
        }

        // 3. Keep the matching shelves glowing
        yield return waitForScannerDuration;

        // 4. Turn off the highlights safely
        foreach (ShelfManager shelf in highlightedShelves)
        {
            if (shelf != null) shelf.StopHighlight();
        }

        // 5. Finish cooldown
        yield return waitForScannerCooldown;
        isScannerOnCooldown = false;
    }
}