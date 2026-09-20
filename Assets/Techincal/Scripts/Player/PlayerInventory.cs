using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // Assuming you are using New Input System

public class PlayerInventory : MonoBehaviour
{
    [Header("Anchors")]
    public Transform activeHandPoint;
    public Transform hiddenTopPoint;
    public Transform hiddenBottomPoint;

    [Header("Settings")]
    public int maxCapacity = 5;
    public float tweenDuration = 0.25f;

    public List<InteractableItem> heldItems = new List<InteractableItem>();
    private int activeIndex = 0;
    private InputManager inputManager;
    private PlayerInteraction playerInteraction;

    public event System.Action OnInventoryChanged;

    public int ActiveIndex {  get { return activeIndex; } private set { } }

    private void Awake()
    {
        inputManager = GetComponent<InputManager>();
        playerInteraction = GetComponent<PlayerInteraction>();
    }

    private void OnEnable()
    {
        inputManager.OnCycleInventory += HandleCycle;
    }

    private void OnDisable()
    {
        inputManager.OnCycleInventory -= HandleCycle;
    }

    private void HandleCycle(float scrollDirection)
    {
        if (heldItems.Count <= 1) return;

        // Hide current item
        GameObject currentItem = heldItems[activeIndex].gameObject;
        Transform hideTarget = scrollDirection > 0 ? hiddenTopPoint : hiddenBottomPoint;

        LeanTween.cancel(currentItem);
        LeanTween.moveLocal(currentItem, hideTarget.localPosition, tweenDuration)
            .setEaseOutBack()
            .setOnComplete(() => currentItem.SetActive(false));

        // Calculate next index
        if (scrollDirection > 0)
            activeIndex = (activeIndex + 1) % heldItems.Count;
        else
            activeIndex = (activeIndex - 1 + heldItems.Count) % heldItems.Count;

        // Show next item
        GameObject nextItem = heldItems[activeIndex].gameObject;
        Transform startTarget = scrollDirection > 0 ? hiddenBottomPoint : hiddenTopPoint;

        nextItem.SetActive(true);
        nextItem.transform.localPosition = startTarget.localPosition;

        playerInteraction.RefreshHoveredShelf();

        AnimateToPoint(nextItem, activeHandPoint);
        OnInventoryChanged?.Invoke();
    }

    public void AddItem(InteractableItem newItem)
    {
        if (heldItems.Count >= maxCapacity) return; // Up to 15 based on upgrades

        // If we are already holding items, animate the current one out of view
        if (heldItems.Count > 0)
        {
            GameObject currentActive = heldItems[activeIndex].gameObject;
            LeanTween.cancel(currentActive);
            LeanTween.moveLocal(currentActive, hiddenBottomPoint.localPosition, tweenDuration)
                .setEaseOutBack()
                .setOnComplete(() => currentActive.SetActive(false));
        }

        // Add the new item and set it as the active index
        heldItems.Add(newItem);
        activeIndex = heldItems.Count - 1;

        // Prepare the new item
        newItem.UpdatePhysics(ItemState.InHand);
        newItem.transform.SetParent(activeHandPoint.parent);

        // Start the new item at the bottom and animate it into the hand
        newItem.transform.localPosition = hiddenBottomPoint.localPosition;
        newItem.gameObject.SetActive(true);

        GameManager.Instance.UnregisterGroundItem(newItem);

        AnimateToPoint(newItem.gameObject, activeHandPoint);
        OnInventoryChanged?.Invoke();
    }

    public void ThrowCurrentItem(float throwForce, Transform cameraTransform)
    {
        if (heldItems.Count == 0) return;

        // 1. Get the current item and remove it from the list
        InteractableItem itemToThrow = heldItems[activeIndex];
        heldItems.RemoveAt(activeIndex);

        // 2. Stop any ongoing tweens so they don't fight the physics engine
        LeanTween.cancel(itemToThrow.gameObject);

        // 3. Unparent and reactivate physics
        itemToThrow.transform.SetParent(null);
        itemToThrow.gameObject.SetActive(true); // In case it was hidden
        itemToThrow.UpdatePhysics(ItemState.Thrown);

        // 4. Apply the throw force
        Rigidbody rb = itemToThrow.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.AddForce(cameraTransform.forward * throwForce, ForceMode.Impulse);

            // Now that it has velocity, tell the sleep manager to watch it
            if (SleepManager.Instance != null)
            {
                SleepManager.Instance.MonitorSingleItem(rb);
            }
        }

        // 5. Readjust the active index and show the next item (if any)
        if (heldItems.Count > 0)
        {
            // Keep index in bounds
            if (activeIndex >= heldItems.Count) activeIndex = heldItems.Count - 1;

            GameObject nextItem = heldItems[activeIndex].gameObject;
            nextItem.SetActive(true);
            nextItem.transform.localPosition = hiddenBottomPoint.localPosition; // Start from bottom

            AnimateToPoint(nextItem, activeHandPoint);
        }
        else
        {
            activeIndex = 0;
        }

        OnInventoryChanged?.Invoke();
    }

    public InteractableItem ExtractCurrentItem()
    {
        if (heldItems.Count == 0) return null;

        InteractableItem itemToExtract = heldItems[activeIndex];
        heldItems.RemoveAt(activeIndex);

        LeanTween.cancel(itemToExtract.gameObject);
        itemToExtract.transform.SetParent(null);
        itemToExtract.gameObject.SetActive(true);

        // Readjust inventory view
        if (heldItems.Count > 0)
        {
            if (activeIndex >= heldItems.Count) activeIndex = heldItems.Count - 1;
            GameObject nextItem = heldItems[activeIndex].gameObject;
            nextItem.SetActive(true);
            nextItem.transform.localPosition = hiddenBottomPoint.localPosition;
            AnimateToPoint(nextItem, activeHandPoint);
        }
        else
        {
            activeIndex = 0;
        }

        OnInventoryChanged?.Invoke();

        return itemToExtract;
    }

    public void RefreshUI() => OnInventoryChanged?.Invoke();

    public bool CanAddItem() => heldItems.Count < maxCapacity;

    private void AnimateToPoint(GameObject obj, Transform target)
    {
        LeanTween.cancel(obj);
        LeanTween.moveLocal(obj, target.localPosition, tweenDuration).setEaseOutBack();
        LeanTween.rotateLocal(obj, target.localEulerAngles, tweenDuration).setEaseOutQuad();
    }
}