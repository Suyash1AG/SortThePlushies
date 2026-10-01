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
    [SerializeField] private float ignoreDistance = 1f;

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

            if (FindTask(out InteractableItem targetItem, out ShelfManager targetShelf))
            {
                yield return StartCoroutine(FetchRoutine(targetItem, targetShelf));
            }
            else
            {
                yield return StartCoroutine(WanderRoutine());
            }
        }
    }

    private bool FindTask(out InteractableItem targetItem, out ShelfManager targetShelf)
    {
        targetItem = null;
        targetShelf = null;

        float sqrIgnoreDist = ignoreDistance * ignoreDistance;

        foreach (InteractableItem item in GameManager.Instance.groundItems)
        {
            // Ignore items that are null, not on the ground, or currently blacklisted as unreachable
            if (item == null || item.currentState != ItemState.OnGround || unreachableItems.Contains(item)) continue;
            if (item.activeTweenId != -1 || item.isTaped) continue;

            foreach (ShelfManager shelf in GameManager.Instance.allShelves)
            {
                if (shelf != null && shelf.CanAcceptItem(item.data.itemType))
                {
                    float sqrDistanceToShelf = (item.transform.position - shelf.transform.position).sqrMagnitude;

                    if (sqrDistanceToShelf <= sqrIgnoreDist)
                    {
                        break;
                    }

                    targetItem = item;
                    targetShelf = shelf;
                    return true;
                }
            }
        }
        return false;
    }

    private IEnumerator FetchRoutine(InteractableItem targetItem, ShelfManager targetShelf)
    {
        isWorking = true;
        agent.speed = runSpeed;

        // PHASE 1: Run to the item
        agent.SetDestination(targetItem.transform.position);

        float timeout = Time.time + 10f;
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

        timeout = Time.time + 15f;
        while (agent.pathPending || agent.remainingDistance > agent.stoppingDistance)
        {
            if (Time.time > timeout) break;
            yield return null;
        }

        agent.ResetPath();

        // PHASE 4: Drop the item
        targetItem.transform.SetParent(null);
        targetItem.currentState = ItemState.OnGround;
        GameManager.Instance.RegisterGroundItem(targetItem);

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.WakeUp();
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
}