using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemDropper : MonoBehaviour
{
    [Header("Drop Settings")]
    [SerializeField] private int dropBatchSize = 100; // How many to teleport & drop per frame

    private BoxCollider[] dropVolumes;

    private WaitForSeconds waitForThreeSeconds = new WaitForSeconds(3);

    private bool isAlreadyRespawning = false;

    private void Awake()
    {
        // Finds all BoxColliders on this object and any child objects attached to it
        dropVolumes = GetComponentsInChildren<BoxCollider>();
    }

    public void GatherAndDrop()
    {
        if (dropVolumes.Length == 0)
        {
            Debug.LogError("No BoxColliders found for PlushieDropper!");
            return;
        }

        if(isAlreadyRespawning) StopCoroutine(GatherAndDropRoutine());
        isAlreadyRespawning = true;
        StartCoroutine(GatherAndDropRoutine());
    }

    private IEnumerator GatherAndDropRoutine()
    {
        SleepManager.Instance.IsExecutionPaused = true;

        // Pull the list directly from your GameManager
        List<InteractableItem> allPlushies = GameManager.Instance.groundItems;

        if (allPlushies == null || allPlushies.Count == 0)
        {
            Debug.LogWarning("Plushie list in GameManager is empty or null.");
            yield break;
        }

        int processedThisFrame = 0;

        foreach (InteractableItem item in allPlushies)
        {
            if (item == null) continue;

            // Teleport to a random spot inside one of the BoxColliders
            item.transform.position = GetRandomPointInVolumes();
            item.transform.rotation = Random.rotation;

            // Ensure the state allows picking up once they land
            item.currentState = ItemState.OnGround;

            // Wake up the physics and hand off to the SleepManager
            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
            }

            processedThisFrame++;

            // Yield to the next frame to spread the physics calculations out
            if (processedThisFrame >= dropBatchSize)
            {
                processedThisFrame = 0;
                yield return null;
            }
        }

        yield return waitForThreeSeconds;
        SleepManager.Instance.IsExecutionPaused = false;
        isAlreadyRespawning = false;
    }

    private Vector3 GetRandomPointInVolumes()
    {
        // 1. Pick a random BoxCollider from the array
        BoxCollider selectedVolume = dropVolumes[Random.Range(0, dropVolumes.Length)];
        Bounds bounds = selectedVolume.bounds;

        // 2. Return a random point inside that specific bounds
        return new Vector3(
            Random.Range(bounds.min.x, bounds.max.x),
            Random.Range(bounds.min.y, bounds.max.y),
            Random.Range(bounds.min.z, bounds.max.z)
        );
    }
}