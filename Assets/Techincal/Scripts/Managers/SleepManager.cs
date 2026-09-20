using UnityEngine;
using System.Collections;

public class SleepManager : MonoBehaviour
{
    public static SleepManager Instance { get; private set; }

    [Header("Settings")]
    public Transform player;
    public float activeRadius = 10f;
    public float sleepRadius = 15f;
    public float checkInterval = 0.5f;

    private WaitForSeconds waitInterval;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        waitInterval = new WaitForSeconds(checkInterval);
    }

    private void Start()
    {
        if (player == null)
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        StartCoroutine(DistanceMonitorRoutine());
    }

    private IEnumerator DistanceMonitorRoutine()
    {
        while (true)
        {
            yield return waitInterval;

            if (player == null || GameManager.Instance == null) continue;

            Vector3 playerPos = player.position;
            float sqrWake = activeRadius * activeRadius;
            float sqrSleep = sleepRadius * sleepRadius;

            for (int i = GameManager.Instance.groundItems.Count - 1; i >= 0; i--)
            {
                InteractableItem item = GameManager.Instance.groundItems[i];

                if (item == null || item.currentState != ItemState.OnGround || item.isTaped || item.activeTweenId != -1)
                    continue;

                Rigidbody rb = item.GetComponent<Rigidbody>();
                if (rb == null) continue;

                float sqrDist = (item.transform.position - playerPos).sqrMagnitude;

                if (sqrDist > sqrSleep)
                {
                    // Only force it to sleep if it has actually stopped moving!
                    if (!rb.isKinematic && rb.linearVelocity.sqrMagnitude < 0.1f)
                    {
                        rb.isKinematic = true;
                    }
                }
                else if (sqrDist < sqrWake)
                {
                    if (rb.isKinematic)
                    {
                        rb.isKinematic = false;
                        rb.WakeUp();
                    }
                }
            }
        }
    }
}