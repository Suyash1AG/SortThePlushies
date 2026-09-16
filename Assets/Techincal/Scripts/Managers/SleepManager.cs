using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework.Constraints;

public class SleepManager : MonoBehaviour
{
    public static SleepManager Instance { get; private set; }

    [Header("Settings")]
    public Transform playerTransform;
    public float wakeDistance = 7f;      // How close the player needs to be to wake up physics
    public float checkInterval = 0.5f;   // How often we run the check

    private List<InteractableItem> groundItems = new List<InteractableItem>();
    private float sqrWakeDistance;
    private WaitForSeconds waitForCheckInterval;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Pre-calculate squared distance for faster math
        sqrWakeDistance = wakeDistance * wakeDistance;

        waitForCheckInterval = new WaitForSeconds(checkInterval);
    }

    private void Start()
    {
        StartCoroutine(ManageSleepStates());
    }

    public void RegisterItem(InteractableItem item)
    {
        if (!groundItems.Contains(item)) groundItems.Add(item);
    }

    public void UnregisterItem(InteractableItem item)
    {
        groundItems.Remove(item);
    }

    private IEnumerator ManageSleepStates()
    {
        while (true)
        {
            yield return waitForCheckInterval;

            if (playerTransform == null) continue;

            Vector3 playerPos = playerTransform.position;

            // Iterate backwards so we can safely remove nulls if items are destroyed
            for (int i = groundItems.Count - 1; i >= 0; i--)
            {
                InteractableItem item = groundItems[i];

                if (item == null)
                {
                    groundItems.RemoveAt(i);
                    continue;
                }

                // We only care about items on the ground
                if (item.currentState == ItemState.OnGround)
                {
                    float sqrDist = (item.transform.position - playerPos).sqrMagnitude;
                    Rigidbody rb = item.GetComponent<Rigidbody>();

                    if (rb != null)
                    {
                        if (sqrDist > sqrWakeDistance)
                        {
                            // Only freeze it if it has basically stopped moving (so thrown items don't freeze mid-air)
                            if (!rb.isKinematic && rb.linearVelocity.sqrMagnitude < 0.1f)
                            {
                                rb.isKinematic = true;
                            }
                        }
                        else
                        {
                            // Player is close, wake it up!
                            if (rb.isKinematic)
                            {
                                rb.isKinematic = false;
                            }
                        }
                    }
                }
            }
        }
    }
}