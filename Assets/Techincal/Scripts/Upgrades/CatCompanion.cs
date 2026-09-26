using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
public class CatCompanion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform mouthPoint;
    [SerializeField] private Animator animator; // Assign your Cat's Animator here

    [Header("Settings")]
    [SerializeField] private float baseCooldown = 10f;
    [SerializeField] private float minCooldown = 1f;
    [SerializeField] private float walkSpeed = 0.325f;
    [SerializeField] private float runSpeed = 1.25f;
    [SerializeField] private float ignoreDistance = 1f; // Ignore items already this close to a matching shelf

    private NavMeshAgent agent;
    private float currentCooldown;
    private bool isWorking = false;
    private WaitForSeconds waitForCatCooldown;
    private WaitForSeconds waitForOneSecond;
    private WaitForSeconds waitForTwoSeconds;

    // Animation Hashes for performance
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
        // Feed the agent's actual speed directly into the Blend Tree.
        // If the agent resets its path, velocity naturally drops to 0, blending back to Idle.
        if (animator != null)
        {
            animator.SetFloat(SpeedParam, agent.velocity.magnitude);
        }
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
            if (item == null || item.currentState != ItemState.OnGround) continue;

            foreach (ShelfManager shelf in GameManager.Instance.allShelves)
            {
                if (shelf != null && shelf.CanAcceptItem(item.data.itemType))
                {
                    // Check how close the item already is to this valid shelf
                    float sqrDistanceToShelf = (item.transform.position - shelf.transform.position).sqrMagnitude;

                    if (sqrDistanceToShelf <= sqrIgnoreDist)
                    {
                        // It's already close enough! Break the shelf loop and check the next item on the ground.
                        break; 
                    }

                    // We found an item that needs moving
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
        agent.speed = runSpeed; // Set sorting speed

        // PHASE 1: Run to the item
        agent.SetDestination(targetItem.transform.position);

        float timeout = Time.time + 10f;
        while (Vector3.Distance(transform.position, targetItem.transform.position) > agent.stoppingDistance + 0.5f)
        {
            if (Time.time > timeout || targetItem.currentState != ItemState.OnGround)
            {
                agent.ResetPath(); // EXPLICIT STOP ON ABORT
                isWorking = false;
                yield break;
            }
            yield return null;
        }

        agent.ResetPath(); // EXPLICIT STOP TO PICK UP ITEM

        // PHASE 2: Pick it up
        Rigidbody rb = targetItem.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        targetItem.currentState = ItemState.PickedByCompanion;
        targetItem.transform.SetParent(mouthPoint);
        targetItem.transform.localPosition = Vector3.zero;

        GameManager.Instance.UnregisterGroundItem(targetItem);

        // PHASE 3: Run to the shelf
        Vector3 dropPoint = targetShelf.transform.position + (targetShelf.transform.forward * 2f);
        agent.SetDestination(dropPoint);

        timeout = Time.time + 15f;
        while (agent.pathPending || agent.remainingDistance > agent.stoppingDistance)
        {
            if (Time.time > timeout) break;
            yield return null;
        }

        agent.ResetPath(); // EXPLICIT STOP TO DROP ITEM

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
        agent.speed = walkSpeed; // Set wandering speed

        Vector3 randomDirection = Random.insideUnitSphere * 5f;
        randomDirection += transform.position;

        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, 5f, 1))
        {
            agent.SetDestination(hit.position);
        }

        yield return new WaitForSeconds(Random.Range(3f, 6f));

        agent.ResetPath(); // EXPLICIT STOP AFTER WANDERING
    }
}