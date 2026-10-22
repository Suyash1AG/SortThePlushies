using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerAbilities : MonoBehaviour
{
    [Header("Ability Visuals")]
    [SerializeField] private Transform leftHiddenPoint;
    [SerializeField] private Transform leftVisiblePoint;
    [SerializeField] private Transform playerCamera;
    [SerializeField] private Transform magnet;
    [SerializeField] private Transform musicBox;
    [SerializeField] private Transform scanner;
    [SerializeField] private GameObject magnetVFX;
    [SerializeField] private GameObject musicBoxVFX;
    [SerializeField] private GameObject scannerVFX;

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
    [SerializeField] private LayerMask interactableLayer;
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
    private WaitForSeconds waitForPiperCooldown;

    private WaitForSeconds waitForMagnetPullSpeed;
    private WaitForSeconds waitForMagnetCooldown;

    private WaitForSeconds waitForTapeShootDuration;
    private WaitForSeconds waitForTapePullDuration;
    private WaitForSeconds waitForTapeCooldown;

    private WaitForSeconds waitForScannerCooldown;

    private void Awake()
    {
        // Cache all durations and cooldown calculations once at startup
        waitForPiperCooldown = new WaitForSeconds(piperCooldown);

        waitForMagnetPullSpeed = new WaitForSeconds(magnetPullSpeed);
        waitForMagnetCooldown = new WaitForSeconds(magnetCooldown);

        waitForTapeShootDuration = new WaitForSeconds(tapeShootDuration);
        waitForTapePullDuration = new WaitForSeconds(tapePullDuration);
        waitForTapeCooldown = new WaitForSeconds(tapeCooldown - (tapeShootDuration + tapePullDuration));

        waitForScannerCooldown = new WaitForSeconds(scannerCooldown);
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

        ResetOtherAbilityVisual(magnet, scanner);
        LeanTween.cancel(musicBox.gameObject);
        musicBox.gameObject.SetActive(true);
        LeanTween.moveLocal(musicBox.gameObject, leftVisiblePoint.localPosition, 0.25f);
        LeanTween.rotateLocal(musicBox.gameObject, leftVisiblePoint.localEulerAngles, 0.25f);
        Instantiate(musicBoxVFX, transform);
        LeanTween.delayedCall(4f, () =>
        {
            LeanTween.moveLocal(musicBox.gameObject, leftHiddenPoint.localPosition, 0.25f);
            LeanTween.rotateLocal(musicBox.gameObject, leftHiddenPoint.localEulerAngles, 0.25f).
            setOnComplete(() =>
            {
                musicBox.gameObject.SetActive(false);
            });
        });

        if (AudioManager.Instance != null && piperSongClip != null)
            AudioManager.Instance.PlayPlayerSFX(piperSongClip, 1f);

        foreach (InteractableItem item in affectedItems)
        {
            item.StartPiedPiperHover();
        }

        LeanTween.delayedCall(piperDuration, () =>
        {
            foreach (InteractableItem item in affectedItems)
            {
                if (item != null) item.ResetVisuals();
            }
        });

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

        ResetOtherAbilityVisual(musicBox, scanner);
        LeanTween.cancel(magnet.gameObject);
        magnet.gameObject.SetActive(true);
        LeanTween.moveLocal(magnet.gameObject, leftVisiblePoint.localPosition, 0.25f);
        LeanTween.rotateLocal(magnet.gameObject, leftVisiblePoint.localEulerAngles, 0.25f);
        Instantiate(magnetVFX, playerCamera);
        LeanTween.delayedCall(2f, () =>
        {
            LeanTween.moveLocal(magnet.gameObject, leftHiddenPoint.localPosition, 0.25f);
            LeanTween.rotateLocal(magnet.gameObject, leftHiddenPoint.localEulerAngles, 0.25f).
            setOnComplete( () =>
            {
                magnet.gameObject.SetActive(false);
            });
        });

        if (AudioManager.Instance != null && magnetHumClip != null)
            AudioManager.Instance.PlayPlayerSFX(magnetHumClip, 0.8f);

        validItems.Sort((a, b) =>
            Vector3.Distance(transform.position, a.transform.position)
            .CompareTo(Vector3.Distance(transform.position, b.transform.position))
        );

        int itemsPulled = 0;

        foreach (InteractableItem item in validItems)
        {
            // FIX 1: Dynamically check the ACTUAL inventory space right now, not the old variable
            if (!inventory.CanAddItem()) break;

            // FIX 2: Ensure it wasn't picked up by something else
            if (item == null || item.currentState != ItemState.OnGround) continue;

            item.UpdatePhysics(ItemState.InHand);

            Collider col = item.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            LeanTween.move(item.gameObject, transform.position + Vector3.up, magnetPullSpeed)
                .setEaseInCubic()
                .setOnComplete(() =>
                {
                    if (col != null) col.enabled = true;

                    // FIX 3: Safety check upon arrival. If full, drop it back to the floor.
                    if (inventory.CanAddItem())
                    {
                        inventory.AddItem(item);
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayGrabSound();
                    }
                    else
                    {
                        item.UpdatePhysics(ItemState.OnGround);
                    }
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

        //Abort and warn the player if inventory is full
        if (!inventory.CanAddItem())
        {
            if (UIManager.Instance != null) UIManager.Instance.ShowPrompt("<color=red>Inventory Full!</color>");
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, 20f, interactableLayer))
        {
            InteractableItem targetItem = hit.collider.GetComponent<InteractableItem>();
            if (targetItem == null) return; // Must hit a plushie to establish the target type

            ItemType targetType = targetItem.data.itemType;
            List<InteractableItem> validItems = new List<InteractableItem>();
            float sqrRadius = tapeRadius * tapeRadius;

            foreach (InteractableItem item in GameManager.Instance.groundItems)
            {
                if (item != null && item.currentState == ItemState.OnGround && item.data.itemType == targetType)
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

        ResetOtherAbilityVisual(musicBox, magnet);
        ResetOtherAbilityVisual(scanner);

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

            // Inside StickyTapeRoutine (Phase 2: The Pull)
            int itemsPulled = 0;
            int projectedCount = inventory.heldItems.Count; // Track expected capacity

            foreach (InteractableItem item in validItems)
            {
                if (itemsPulled >= tapeMaxItems) break;

                // FIX 1: Stop pulling if our projected count hits max capacity
                if (projectedCount >= inventory.maxCapacity) break;

                // FIX 2: Ensure it wasn't picked up manually during the shoot animation
                if (item == null || item.currentState != ItemState.OnGround) continue;

                item.UpdatePhysics(ItemState.InHand);
                projectedCount++; // Reserve the slot

                LeanTween.move(item.gameObject, leftHandPoint.position, tapePullDuration)
                    .setOnComplete(() =>
                    {
                        // FIX 3: If you manually filled the inventory while it was flying, drop it.
                        if (inventory.CanAddItem())
                        {
                            inventory.AddItem(item);
                        }
                        else
                        {
                            item.UpdatePhysics(ItemState.OnGround);
                        }
                    });

                itemsPulled++;
            }

            LeanTween.value(gameObject, hitPoint, dropPoint, tapePullDuration)
                .setOnUpdate((Vector3 val) =>
                {
                    tapeLine.SetPosition(0, leftHandPoint.position);
                    tapeLine.SetPosition(1, val);
                });

            yield return waitForTapePullDuration;
            tapeLine.enabled = false;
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

        ResetOtherAbilityVisual(musicBox, magnet);
        LeanTween.cancel(scanner.gameObject);
        scanner.gameObject.SetActive(true);
        LeanTween.moveLocal(scanner.gameObject, leftVisiblePoint.localPosition, 0.25f);
        LeanTween.rotateLocal(scanner.gameObject, leftVisiblePoint.localEulerAngles, 0.25f);
        Instantiate(scannerVFX, transform);
        LeanTween.delayedCall(2f, () =>
        {
            LeanTween.moveLocal(scanner.gameObject, leftHiddenPoint.localPosition, 0.25f);
            LeanTween.rotateLocal(scanner.gameObject, leftHiddenPoint.localEulerAngles, 0.25f).
            setOnComplete(() =>
            {
                scanner.gameObject.SetActive(false);
            });
        });

        if (AudioManager.Instance != null && scannerPingClip != null) 
            AudioManager.Instance.PlayPlayerSFX(scannerPingClip, 1f);

        // Turn them on using the list we already built!
        foreach (ShelfManager shelf in highlightedShelves)
        {
            if (shelf != null) shelf.StartHighlight();
        }

        // Turn them off
        LeanTween.delayedCall(scannerDuration, () =>
        {
            foreach (ShelfManager shelf in highlightedShelves)
            {
                if (shelf != null) shelf.StopHighlight();
            }
        });

        yield return waitForScannerCooldown;
        isScannerOnCooldown = false;
    }

    private void ResetOtherAbilityVisual(Transform abilityVisual1 = null, Transform abilityVisual2 = null)
    {
        if (abilityVisual1 != null && abilityVisual1.gameObject.activeSelf)
        {
            LeanTween.cancel(abilityVisual1.gameObject);
            LeanTween.moveLocal(abilityVisual1.gameObject, leftHiddenPoint.localPosition, 0.25f);
            LeanTween.rotateLocal(abilityVisual1.gameObject, leftHiddenPoint.localEulerAngles, 0.25f);
            LeanTween.delayedCall(0.25f , () => { abilityVisual1.gameObject.SetActive(false); });
        }
        if (abilityVisual2 != null && abilityVisual2.gameObject.activeSelf)
        {
            LeanTween.cancel(abilityVisual2.gameObject);
            LeanTween.moveLocal(abilityVisual2.gameObject, leftHiddenPoint.localPosition, 0.25f);
            LeanTween.rotateLocal(abilityVisual2.gameObject, leftHiddenPoint.localEulerAngles, 0.25f);
            LeanTween.delayedCall(0.25f, () => { abilityVisual2.gameObject.SetActive(false); });
        }
    }
}