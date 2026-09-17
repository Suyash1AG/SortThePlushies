using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SleepManager : MonoBehaviour
{
    public static SleepManager Instance { get; private set; }

    [Header("Settings")]
    public float wakeRadius = 4f;
    public float minAwakeTime = 0.5f; // Grace period before sleep is allowed
    public float maxAwakeTime = 4f;   // Hard timeout limit
    public LayerMask interactableLayer;

    private WaitForSeconds waitForHalfSecond;
    private bool isMonitoring = false;

    private struct TrackedItem
    {
        public Rigidbody rb;
        public float wakeTimestamp;
    }

    private List<TrackedItem> awakeItems = new List<TrackedItem>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        waitForHalfSecond = new WaitForSeconds(0.5f);
    }

    public void WakeItemsAtPosition(Vector3 position)
    {
        Collider[] colliders = Physics.OverlapSphere(position, wakeRadius, interactableLayer);

        foreach (Collider col in colliders)
        {
            if (col.TryGetComponent<InteractableItem>(out InteractableItem item) && item.currentState == ItemState.OnGround)
            {
                Rigidbody rb = item.GetComponent<Rigidbody>();
                if (rb != null && rb.isKinematic)
                {
                    rb.isKinematic = false;
                    AddTrackedItem(rb);
                }
            }
        }

        if (!isMonitoring && awakeItems.Count > 0) StartCoroutine(MonitorAwakeItems());
    }

    public void MonitorSingleItem(Rigidbody rb)
    {
        if (rb != null)
        {
            AddTrackedItem(rb);
            if (!isMonitoring && awakeItems.Count > 0) StartCoroutine(MonitorAwakeItems());
        }
    }

    private void AddTrackedItem(Rigidbody rb)
    {
        for (int i = 0; i < awakeItems.Count; i++)
        {
            if (awakeItems[i].rb == rb) return;
        }

        awakeItems.Add(new TrackedItem { rb = rb, wakeTimestamp = Time.time });
    }

    private IEnumerator MonitorAwakeItems()
    {
        isMonitoring = true;

        while (awakeItems.Count > 0)
        {
            for (int i = awakeItems.Count - 1; i >= 0; i--)
            {
                TrackedItem item = awakeItems[i];

                if (item.rb == null || item.rb.isKinematic)
                {
                    awakeItems.RemoveAt(i);
                    continue;
                }

                float elapsedTime = Time.time - item.wakeTimestamp;

                bool hasTimedOut = elapsedTime >= maxAwakeTime;
                bool isPastMinTime = elapsedTime >= minAwakeTime;
                bool hasStoppedMoving = item.rb.linearVelocity.sqrMagnitude < 0.2f && item.rb.angularVelocity.sqrMagnitude < 0.2f;

                // Force sleep if it timed out, OR if it passed the minimum time AND stopped moving
                if (hasTimedOut || (isPastMinTime && hasStoppedMoving))
                {
                    item.rb.isKinematic = true;
                    awakeItems.RemoveAt(i);
                }
            }

            yield return waitForHalfSecond;
        }

        isMonitoring = false;
    }
}