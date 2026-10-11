using UnityEngine;
using System.Collections;

public class SleepManager : MonoBehaviour
{
    public static SleepManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform cat;
    [SerializeField] private float activeRadius = 5f;
    [SerializeField] private float sleepRadius = 10f;
    [SerializeField] private float checkInterval = 0.5f;

    private WaitForSeconds waitInterval;

    private bool isExecutionPaused = false;

    public bool IsExecutionPaused { get { return isExecutionPaused; } set { isExecutionPaused = value; } }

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

            if (!isExecutionPaused)
            {
                if (player == null || GameManager.Instance == null) continue;

                Vector3 playerPos = player.position;

                // Check if the cat is actually spawned and active in the scene
                bool hasCat = (cat != null && cat.gameObject.activeInHierarchy);
                Vector3 catPos = hasCat ? cat.position : Vector3.zero;

                float sqrWake = activeRadius * activeRadius;
                float sqrSleep = sleepRadius * sleepRadius;

                for (int i = GameManager.Instance.groundItems.Count - 1; i >= 0; i--)
                {
                    InteractableItem item = GameManager.Instance.groundItems[i];

                    if (item == null || item.currentState != ItemState.OnGround || item.isTaped || item.activeTweenId != -1)
                        continue;

                    Rigidbody rb = item.Rb;
                    if (rb == null) continue;

                    // Calculate distance to both entities
                    float sqrDistToPlayer = (item.transform.position - playerPos).sqrMagnitude;
                    float sqrDistToCat = hasCat ? (item.transform.position - catPos).sqrMagnitude : float.MaxValue;

                    // Use the distance of whoever is closest to the item
                    float sqrDist = Mathf.Min(sqrDistToPlayer, sqrDistToCat);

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
}