using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
public class CatCompanion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform mouthPoint;
    [SerializeField] private Animator animator;

    [Header("Settings")]
    [SerializeField] private float baseCooldown = 10f;
    [SerializeField] private float minCooldown = 1f;
    [SerializeField] private float walkSpeed = 0.325f;
    [SerializeField] private float runSpeed = 1.25f;

    [Header("Audio")]
    [SerializeField] private AudioSource catAudioSource;
    [SerializeField] private AudioClip[] pawStepClips;
    [SerializeField] private AudioClip[] meowClips;
    [SerializeField] private float baseStepInterval = 0.4f;

    private NavMeshAgent agent;
    private float currentCooldown;
    private bool isWorking = false;
    private float stepTimer;

    private WaitForSeconds waitForCatCooldown;
    private WaitForSeconds waitForOneSecond;
    private WaitForSeconds waitForTwoSeconds;

    // Blacklist to prevent the cat from getting stuck in an infinite loop targeting an unreachable item
    private HashSet<InteractableItem> unreachableItems = new HashSet<InteractableItem>();

    private static readonly int SpeedParam = Animator.StringToHash("Speed");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        currentCooldown = baseCooldown;
        waitForCatCooldown = new WaitForSeconds(currentCooldown);
        waitForOneSecond = new WaitForSeconds(1f);
        waitForTwoSeconds = new WaitForSeconds(2f);

        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        StartCoroutine(CatBrainRoutine());
        GameEvents.OnCatDeployed?.Invoke();
    }

    private void Update()
    {
        float currentSpeed = agent.velocity.magnitude;

        if (animator != null)
        {
            animator.SetFloat(SpeedParam, currentSpeed);
        }

        HandlePawSteps(currentSpeed);
    }

    private void HandlePawSteps(float currentSpeed)
    {
        if (currentSpeed > 0.05f)
        {
            stepTimer -= Time.deltaTime;

            if (stepTimer <= 0f)
            {
                PlayPawStep();
                float speedMultiplier = walkSpeed / currentSpeed;
                stepTimer = baseStepInterval * speedMultiplier;
            }
        }
        else
        {
            stepTimer = 0f;
        }
    }

    private void PlayPawStep()
    {
        if (pawStepClips == null || pawStepClips.Length == 0 || catAudioSource == null) return;

        AudioClip clip = pawStepClips[Random.Range(0, pawStepClips.Length)];
        catAudioSource.pitch = Random.Range(0.9f, 1.15f);
        catAudioSource.PlayOneShot(clip, 0.3f);
    }

    private void PlayMeow()
    {
        if (meowClips == null || meowClips.Length == 0 || catAudioSource == null) return;

        AudioClip clip = meowClips[Random.Range(0, meowClips.Length)];
        catAudioSource.pitch = Random.Range(0.9f, 1.1f);
        catAudioSource.PlayOneShot(clip, 0.7f);
    }

    public void FeedCat(float reductionAmount)
    {
        currentCooldown = Mathf.Max(minCooldown, currentCooldown - reductionAmount);
        waitForCatCooldown = new WaitForSeconds(currentCooldown);
    }

    private IEnumerator CatBrainRoutine()
    {
        yield return waitForTwoSeconds;

        while (true)
        {
            if (isWorking || GameManager.Instance == null)
            {
                yield return waitForOneSecond;
                continue;
            }

            InteractableItem targetItem = null;
            ShelfManager targetShelf = null;

            // Wait for the multi-frame search to finish
            yield return StartCoroutine(FindTaskRoutine((item, shelf) =>
            {
                targetItem = item;
                targetShelf = shelf;
            }));

            if (targetItem != null && targetShelf != null)
            {
                yield return StartCoroutine(FetchRoutine(targetItem, targetShelf));
            }
            else
            {
                yield return StartCoroutine(WanderRoutine());
            }
        }
    }

    private IEnumerator FindTaskRoutine(System.Action<InteractableItem, ShelfManager> onTaskComplete)
    {
        InteractableItem bestItem = null;
        float closestDistanceSqr = float.MaxValue;

        int itemsProcessedThisFrame = 0;
        int batchSize = 100;

        // 1. Iterate backwards to prevent collection modified errors when the player picks things up
        for (int i = GameManager.Instance.groundItems.Count - 1; i >= 0; i--)
        {
            // Safety check in case the player grabbed a ton of items during the yield frame
            if (i >= GameManager.Instance.groundItems.Count) continue;

            InteractableItem item = GameManager.Instance.groundItems[i];

            // Ignore items that are null, not on the ground, or currently blacklisted as unreachable
            if (item == null || item.currentState != ItemState.OnGround || unreachableItems.Contains(item)) continue;
            if (item.activeTweenId != -1 || item.isTaped) continue;

            float sqrDistanceToCat = (item.transform.position - transform.position).sqrMagnitude;

            if (sqrDistanceToCat < closestDistanceSqr)
            {
                bestItem = item;
                closestDistanceSqr = sqrDistanceToCat;
            }

            // Yield execution to the next frame if we hit the batch limit
            itemsProcessedThisFrame++;
            if (itemsProcessedThisFrame >= batchSize)
            {
                itemsProcessedThisFrame = 0;
                yield return null;
            }
        }

        ShelfManager bestShelf = null;

        // 2. Once the closest item is locked in, find its matching shelf
        if (bestItem != null)
        {
            foreach (ShelfManager shelf in GameManager.Instance.allShelves)
            {
                if (shelf != null && shelf.CanAcceptItem(bestItem.data.itemType))
                {
                    foreach (ShelfRow row in shelf.rows)
                    {
                        if (row.CanAcceptItem(bestItem.data.itemType))
                        {
                            bestShelf = shelf;
                            break;
                        }
                    }
                }
            }
        }

        // 3. Return the results
        onTaskComplete?.Invoke(bestItem, bestShelf);
    }

    private IEnumerator FetchRoutine(InteractableItem targetItem, ShelfManager targetShelf)
    {
        isWorking = true;
        agent.speed = runSpeed;

        // PHASE 1: Run to the item
        agent.SetDestination(targetItem.transform.position);

        float timeout = Time.time + 60f;
        float stuckTimer = 0f;
        Vector3 lastPos = transform.position;

        while (Vector3.Distance(transform.position, targetItem.transform.position) > agent.stoppingDistance + 0.5f)
        {
            if (Time.time > timeout || targetItem.currentState != ItemState.OnGround || targetItem.activeTweenId != -1 || targetItem.isTaped)
            {
                agent.ResetPath();
                isWorking = false;
                yield break;
            }

            // Stuck detection: If the cat hasn't physically moved much over time
            if ((transform.position - lastPos).sqrMagnitude < 0.01f)
            {
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= 3f)
                {
                    // Blacklist the item so the cat doesn't immediately target it again
                    unreachableItems.Add(targetItem);
                    agent.ResetPath();
                    isWorking = false;
                    yield break;
                }
            }
            else
            {
                // Reset the stuck timer if the cat is moving properly
                lastPos = transform.position;
                stuckTimer = 0f;
            }

            yield return null;
        }

        agent.ResetPath();

        // PHASE 2: Pick it up
        Rigidbody rb = targetItem.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        targetItem.currentState = ItemState.PickedByCompanion;
        targetItem.transform.SetParent(mouthPoint);
        targetItem.transform.localPosition = Vector3.zero;

        GameManager.Instance.UnregisterGroundItem(targetItem);
        PlayMeow();

        // PHASE 3: Run to the shelf
        Vector3 dropPoint = targetShelf.transform.position + (targetShelf.transform.forward * 2f);
        agent.SetDestination(dropPoint);

        while (agent.pathPending || agent.remainingDistance > agent.stoppingDistance)
        {
            if (Time.time > timeout) break;
            yield return null;
        }

        agent.ResetPath();

        // PHASE 4: Sort or Drop the item
        targetItem.transform.SetParent(null);

        ShelfRow targetRow = null;
        foreach (ShelfRow row in targetShelf.rows)
        {
            if (row.CanAcceptItem(targetItem.data.itemType))
            {
                targetRow = row;
                break;
            }
        }

        if (targetRow != null)
        {
            // Directly snap it into the shelf's logic array
            targetRow.PlaceItem(targetItem);
            GameEvents.OnCatSortedPlushie?.Invoke();
        }
        else
        {
            // Fallback just in case the player filled the row while the cat was running
            targetItem.transform.SetParent(null);
            targetItem.currentState = ItemState.OnGround;
            GameManager.Instance.RegisterGroundItem(targetItem);
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.WakeUp();
            }
        }

        // PHASE 5: Rest
        yield return waitForCatCooldown;
        isWorking = false;
    }

    private IEnumerator WanderRoutine()
    {
        agent.speed = walkSpeed;

        // If the cat is wandering, it means there were no valid fetch targets left.
        // We clear the blacklist here so it can retry unreachable items later in case they fell down.
        unreachableItems.Clear();

        Vector3 randomDirection = Random.insideUnitSphere * 5f;
        randomDirection += transform.position;

        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, 5f, 1))
        {
            agent.SetDestination(hit.position);
        }

        yield return new WaitForSeconds(Random.Range(3f, 6f));

        agent.ResetPath();
    }

    public void ApplyCatnip(float duration) => StartCoroutine(CatnipRoutine(duration));

    private IEnumerator CatnipRoutine(float duration)
    {
        float oldRun = runSpeed;
        float oldWalk = walkSpeed;
        float oldCooldown = currentCooldown;

        runSpeed *= 7f;
        walkSpeed *= 7f;
        currentCooldown = 0f;
        animator.speed *= 7f;
        waitForCatCooldown = new WaitForSeconds(0f);
        waitForOneSecond = new WaitForSeconds(0f);
        waitForTwoSeconds = new WaitForSeconds(0f);
        if (agent != null) agent.speed = runSpeed;

        yield return new WaitForSeconds(duration);

        runSpeed = oldRun;
        walkSpeed = oldWalk;
        currentCooldown = oldCooldown;
        animator.speed = 1f;
        waitForCatCooldown = new WaitForSeconds(currentCooldown);
        waitForOneSecond = new WaitForSeconds(1f);
        waitForTwoSeconds = new WaitForSeconds(2f);
        if (agent != null) agent.speed = walkSpeed;
    }
}