using UnityEngine;
using UnityEngine.AI;

public class CustomerAI : MonoBehaviour
{
    public enum CustomerState
    {
        Spawned,
        WaitingInQueue,
        MovingToCounter,
        WaitingForPizza,
        PickPizza,
        GoingToSeat,
        Eating,
        Paying,
        Exit
    }

    public NavMeshAgent agent;
    public PizzaCounterService counterService; // Assign PizzaCounterService on the counter.
    public CounterQueueManager counterQueueManager; // Assign queue manager with queuePoints[0] closest to counter.
    public TableManager tableManager; // Assign TableManager or leave empty for singleton.
    public Transform counterServicePoint; // Fallback if no CounterQueueManager exists.
    public Transform exitPoint;
    public float counterWaitTime = 0.5f;
    public float eatingTime = 3f;
    public float payingTime = 0.4f;
    public float pizzaPollInterval = 0.35f;
    public float seatSearchInterval = 0.35f;
    public float stuckWarningTime = 12f;
    public float moveSpeed = 5.5f;
    public float acceleration = 14f;
    public float stoppingDistance = 0.4f;
    public bool debugLogs = true;
    public Transform pizzaCarryPoint; // Optional. Assign hand/chest point. If empty, script creates one.
    public Animator animator; // Optional Animator to control animations
    public Vector3 pizzaLocalScale = Vector3.one; // Override pizza visual scale when attached

    public Seat assignedSeat;
    public CustomerState currentState = CustomerState.Spawned;

    private float stateTimer;
    private float totalTimeInState;
    private float lastStuckLogTime = -999f;
    private bool joinedCounterQueue;
    private bool hasPizza;
    private bool isHoldingForSeat;
    private Vector3 holdingPosition;
    private Transform spawnPoint;
    private Transform queueTarget;
    private GameObject carriedPizza;
    private TableSeat assignedLegacySeat;
    private TablePizzaStack assignedTablePizzaStack;
    private int _customerId; // For readable logging

    private void Awake()
    {
        _customerId = GetInstanceID() % 1000;

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (counterService == null)
            counterService = FindFirstObjectByType<PizzaCounterService>();

        if (counterService == null)
            counterService = FindNearest<PizzaCounterService>();

        if (counterQueueManager == null)
            counterQueueManager = FindFirstObjectByType<CounterQueueManager>();

        if (counterQueueManager == null)
            counterQueueManager = FindNearest<CounterQueueManager>();

        if (tableManager == null)
            tableManager = TableManager.Instance != null ? TableManager.Instance : FindFirstObjectByType<TableManager>();

        if (animator == null)
            Debug.LogWarning("[CustomerAI] No Animator assigned - this customer will not animate. Assign one in the Inspector or via CustomerAnimatorSetup.", this);

        SetupAgent();
    }

    private T FindNearest<T>() where T : Component
    {
        T[] all = FindObjectsOfType<T>();
        if (all == null || all.Length == 0) return null;

        T best = null;
        float bestDist = float.MaxValue;
        Vector3 myPos = transform.position;

        foreach (var c in all)
        {
            if (c == null) continue;
            float d = Vector3.Distance(myPos, c.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }

        return best;
    }

    private void Start()
    {
        if (currentState == CustomerState.Spawned)
            JoinCounterQueue();
    }

    /// <summary>
    /// Initializes and starts a pooled or freshly spawned customer instance.
    /// </summary>
    public void InitAndStart(Transform spawn)
    {
        spawnPoint = spawn;
        currentState = CustomerState.Spawned;
        stateTimer = 0f;
        totalTimeInState = 0f;
        hasPizza = false;
        joinedCounterQueue = false;
        isHoldingForSeat = false;
        queueTarget = null;

        ClearCarriedPizza();
        ReleaseHoldingSlot();

        if (agent != null && agent.isActiveAndEnabled)
        {
            if (spawn != null && agent.isOnNavMesh)
                agent.Warp(spawn.position);

            agent.isStopped = false;
        }

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("Eating", false);
        }

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Customer Spawned (id {_customerId}).", this);

        JoinCounterQueue();
    }

    /// <summary>
    /// Performs complete safe cleanup of all reservations, coroutines, and references before recycling to pool.
    /// </summary>
    public void SafeCleanupAndReset()
    {
        StopAllCoroutines();

        ClearCarriedPizza();
        LeaveCounterQueue();
        ReleaseHoldingSlot();

        if (assignedSeat != null)
        {
            assignedSeat.ForceRelease();
            assignedSeat = null;
        }

        if (assignedLegacySeat != null)
        {
            assignedLegacySeat.Free();
            assignedLegacySeat = null;
        }

        if (assignedTablePizzaStack != null)
        {
            assignedTablePizzaStack.currentCustomer = null;
            assignedTablePizzaStack.customerWaitingForFood = false;
            assignedTablePizzaStack = null;
        }

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("Eating", false);
        }

        currentState = CustomerState.Spawned;
        hasPizza = false;
        isHoldingForSeat = false;
        joinedCounterQueue = false;
        queueTarget = null;
    }

    public void SetPoints(Transform spawn, Transform[] queue, Transform[] tables, Transform exit)
    {
        spawnPoint = spawn;
        exitPoint = exit;
        InitAndStart(spawn);
    }

    private void Update()
    {
        if (animator != null && agent != null)
            animator.SetFloat("Speed", agent.velocity.magnitude);

        totalTimeInState += Time.deltaTime;

        switch (currentState)
        {
            case CustomerState.WaitingInQueue:
                UpdateWaitingInQueue();
                break;

            case CustomerState.MovingToCounter:
                UpdateMovingToCounter();
                break;

            case CustomerState.WaitingForPizza:
                UpdateWaitingForPizza();
                break;

            case CustomerState.PickPizza:
                UpdateHoldingForSeat();
                break;

            case CustomerState.GoingToSeat:
                UpdateGoingToSeat();
                break;

            case CustomerState.Eating:
                UpdateEating();
                break;

            case CustomerState.Paying:
                UpdatePaying();
                break;

            case CustomerState.Exit:
                UpdateExit();
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────
    //  STATE HANDLERS
    // ─────────────────────────────────────────────────────────────────

    private void UpdateWaitingInQueue()
    {
        if (queueTarget != null)
            PinAgent(queueTarget.position, queueTarget.rotation);

        if (counterQueueManager != null && !counterQueueManager.IsFirst(this))
        {
            stateTimer = 0f;
            CheckStuck("waiting behind other customers in queue");
            return;
        }

        stateTimer += Time.deltaTime;
        if (stateTimer >= counterWaitTime)
            ChangeState(CustomerState.WaitingForPizza);
    }

    private void UpdateMovingToCounter()
    {
        if (HasReachedDestination())
        {
            StopAtQueuePoint();
            return;
        }

        CheckStuck("still walking toward the counter queue slot");
    }

    private void UpdateWaitingForPizza()
    {
        // Defensive re-check: only the front-of-queue customer may ever claim a pizza,
        // even if queue bookkeeping changes underneath us.
        if (counterQueueManager != null && !counterQueueManager.IsFirst(this))
        {
            ChangeState(CustomerState.WaitingInQueue);
            return;
        }

        stateTimer += Time.deltaTime;
        if (stateTimer < pizzaPollInterval)
            return;

        stateTimer = 0f;

        if (counterService == null)
        {
            CheckStuck("no PizzaCounterService assigned");
            return;
        }

        if (!counterService.CanServePizza())
        {
            CheckStuck("no pizza available on the counter stack yet");
            return;
        }

        if (!counterService.ServePizzaToCustomer(this))
        {
            // Pizza was taken by someone else between the check and the claim this tick.
            CheckStuck("pizza was claimed by another customer this frame");
            return;
        }

        hasPizza = true;
        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Customer reserved pizza (id {_customerId}).", this);
        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Customer picked pizza (id {_customerId}).", this);

        // Free the queue slot immediately so the next customer can be served —
        // this customer no longer needs to stand at the counter.
        LeaveCounterQueue();

        ChangeState(CustomerState.PickPizza);
        TryClaimSeatOrHold();
    }

    private void UpdateHoldingForSeat()
    {
        PinAgent(holdingPosition, transform.rotation);

        stateTimer += Time.deltaTime;
        if (stateTimer < seatSearchInterval)
        {
            CheckStuck("holding with pizza, waiting for a free seat");
            return;
        }

        stateTimer = 0f;
        TryClaimSeatOrHold();
    }

    private void UpdateGoingToSeat()
    {
        if (HasReachedDestination())
        {
            SitAndEat();
            return;
        }

        CheckStuck("walking to the assigned seat");
    }

    private void UpdateEating()
    {
        PinAgent(transform.position, transform.rotation);

        stateTimer += Time.deltaTime;
        if (stateTimer >= eatingTime)
            FinishEatingAndPay();
    }

    private void UpdatePaying()
    {
        PinAgent(transform.position, transform.rotation);

        stateTimer += Time.deltaTime;
        if (stateTimer >= payingTime)
            EnterExit();
    }

    private void UpdateExit()
    {
        if (HasReachedDestination())
        {
            if (debugLogs || DebugConfig.Enabled)
                Debug.Log($"[CustomerAI] Reached exit point. Despawning (id {_customerId}).", this);
            DespawnSelf();
            return;
        }

        CheckStuck("walking to the exit point");
    }

    // ─────────────────────────────────────────────────────────────────
    //  STATE TRANSITIONS
    // ─────────────────────────────────────────────────────────────────

    private void ChangeState(CustomerState next)
    {
        if (currentState == next)
            return;

        currentState = next;
        stateTimer = 0f;
        totalTimeInState = 0f;
        lastStuckLogTime = -999f;
    }

    private void CheckStuck(string reason)
    {
        if (totalTimeInState < stuckWarningTime)
            return;

        if (Time.time - lastStuckLogTime < stuckWarningTime)
            return;

        lastStuckLogTime = Time.time;
        Debug.LogWarning($"[CustomerAI] Customer {_customerId} has been in state {currentState} for {totalTimeInState:F1}s. Reason: {reason}", this);
    }

    public void SetCounterQueueTarget(Transform target)
    {
        if (target == null || agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return;

        if (queueTarget == target && currentState == CustomerState.WaitingInQueue)
            return;

        queueTarget = target;
        ChangeState(CustomerState.MovingToCounter);
        agent.isStopped = false;
        agent.SetDestination(target.position);
        if (animator != null)
            animator.SetBool("IsMoving", true);
    }

    public void SetQueueTarget(Transform target)
    {
        SetCounterQueueTarget(target);
    }

    public bool IsWaitingForFood()
    {
        return currentState == CustomerState.WaitingInQueue
            || currentState == CustomerState.MovingToCounter
            || currentState == CustomerState.WaitingForPizza;
    }

    public void ReceiveFood()
    {
        StartEatingFromExternalCall();
    }

    public void ReceiveFood(GameObject servedPizzaPrefab)
    {
        if (servedPizzaPrefab != null)
        {
            CustomerShowAI show = GetComponentInChildren<CustomerShowAI>();
            if (show != null)
            {
                show.pizzaLocalScale = pizzaLocalScale;
                show.AttachPizza(servedPizzaPrefab);
            }
            else
            {
                TakePizzaFromCounter(null, servedPizzaPrefab);
            }
        }

        hasPizza = true;
        LeaveCounterQueue();
        StartEatingFromExternalCall();
    }

    public void ReceiveFood(GameObject servedPizzaPrefab, bool showPlacedPizza)
    {
        ReceiveFood(servedPizzaPrefab);
    }

    public void TakePizzaFromCounter(GameObject pizzaVisual, GameObject pizzaPrefab)
    {
        ClearCarriedPizza();

        if (pizzaVisual == null && pizzaPrefab != null)
            pizzaVisual = Instantiate(pizzaPrefab);

        if (pizzaVisual == null)
            return;

        Transform carryPoint = GetPizzaCarryPoint();
        pizzaVisual.transform.SetParent(carryPoint, false);
        pizzaVisual.transform.localPosition = Vector3.zero;
        pizzaVisual.transform.localRotation = Quaternion.identity;
        pizzaVisual.transform.localScale = pizzaLocalScale != Vector3.zero ? pizzaLocalScale : pizzaVisual.transform.localScale;
        carriedPizza = pizzaVisual;

        if (debugLogs)
            Debug.Log("[CustomerAI] Pizza visual attached to customer.", this);
    }

    private void JoinCounterQueue()
    {
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return;

        if (counterQueueManager != null)
        {
            if (!counterQueueManager.JoinQueue(this))
            {
                if (debugLogs)
                    Debug.Log("[CustomerAI] Queue full. Customer despawned.", this);
                DespawnSelf();
                return;
            }

            joinedCounterQueue = true;
            if (debugLogs || DebugConfig.Enabled)
                Debug.Log($"[CustomerAI] Customer entered queue (id {_customerId}).", this);
            return;
        }

        Transform target = counterServicePoint != null ? counterServicePoint : counterService != null ? counterService.transform : null;
        if (target == null)
            return;

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Customer entered queue (id {_customerId}).", this);

        SetCounterQueueTarget(target);
    }

    private bool TryClaimSeatOrHold()
    {
        if (TryReserveSeatAndMove())
        {
            ReleaseHoldingSlot();
            return true;
        }

        EnterHoldingForSeat();
        return false;
    }

    private void EnterHoldingForSeat()
    {
        holdingPosition = counterQueueManager != null
            ? counterQueueManager.GetHoldingPosition(this)
            : transform.position;

        isHoldingForSeat = true;
        ChangeState(CustomerState.PickPizza);
    }

    private void ReleaseHoldingSlot()
    {
        if (!isHoldingForSeat)
            return;

        isHoldingForSeat = false;
        if (counterQueueManager != null)
            counterQueueManager.ReleaseHolding(this);
    }

    private bool TryReserveSeatAndMove()
    {
        if (tableManager == null)
            tableManager = TableManager.Instance != null ? TableManager.Instance : FindFirstObjectByType<TableManager>();

        if (tableManager == null)
            return false;

        assignedSeat = tableManager.GetAvailableSeat(this);
        assignedLegacySeat = null;

        if (assignedSeat == null)
        {
            assignedLegacySeat = tableManager.GetAvailableLegacySeat(this);
            if (assignedLegacySeat == null)
                return false;
        }

        if (assignedSeat == null && assignedLegacySeat == null)
        {
            if (debugLogs)
                Debug.LogWarning($"[CustomerAI] Reservation reported success but AssignedSeat is null for customer {_customerId}. Aborting reservation.", this);
            return false;
        }

        assignedTablePizzaStack = assignedSeat != null
            ? assignedSeat.GetComponentInParent<TablePizzaStack>()
            : assignedLegacySeat != null
                ? assignedLegacySeat.GetComponentInParent<TablePizzaStack>()
                : null;

        if (assignedTablePizzaStack != null)
        {
            assignedTablePizzaStack.currentCustomer = this;
            assignedTablePizzaStack.customerWaitingForFood = !hasPizza;
        }

        Transform seatTarget = GetSeatTarget();
        if (seatTarget == null)
        {
            ClearAssignedTablePizzaStack();
            ReleaseReservedSeat();
            return false;
        }

        if (!SetDestinationToTarget(seatTarget.position))
        {
            if (debugLogs)
                Debug.Log($"[CustomerAI] Seat target unreachable for customer {_customerId}. Releasing seat.", this);
            ClearAssignedTablePizzaStack();
            ReleaseReservedSeat();
            return false;
        }

        ChangeState(CustomerState.GoingToSeat);
        if (animator != null)
            animator.SetBool("IsMoving", true);

        string seatName = assignedSeat != null ? assignedSeat.gameObject.name : assignedLegacySeat != null ? assignedLegacySeat.gameObject.name : "Unknown";

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Assigned table: {_customerId} -> {seatName}.", this);
        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Moving to table (id {_customerId}).", this);

        return true;
    }

    private void SitAndEat()
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = true;

        if (assignedSeat == null && assignedLegacySeat == null)
        {
            Debug.LogError($"[CustomerAI] Customer {_customerId} reached a seat destination with no AssignedSeat. Forcing exit to avoid a stuck customer.", this);
            EnterExit();
            return;
        }

        if (assignedSeat != null)
        {
            assignedSeat.Occupy(this);
        }

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Reached table (id {_customerId}).", this);

        Transform seatTarget = GetSeatTarget();
        if (seatTarget != null && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.Warp(seatTarget.position);
            transform.rotation = seatTarget.rotation;
        }

        if (hasPizza && carriedPizza != null)
        {
            PlacePizzaOnTable();
            if (assignedTablePizzaStack != null)
                assignedTablePizzaStack.customerWaitingForFood = false;
        }

        ChangeState(CustomerState.Eating);

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetTrigger("Eat");
            animator.SetBool("Eating", true);
        }

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Started eating (id {_customerId}).", this);
    }

    private void FinishEatingAndPay()
    {
        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Finished eating (id {_customerId}).", this);

        if (assignedSeat != null)
        {
            if (assignedSeat.OccupyingCustomer == this)
                assignedSeat.Free(this);
            else
                assignedSeat.ForceRelease();

            assignedSeat = null;
        }

        if (assignedTablePizzaStack != null)
        {
            assignedTablePizzaStack.currentCustomer = null;
            assignedTablePizzaStack.customerWaitingForFood = false;
            assignedTablePizzaStack = null;
        }

        if (assignedLegacySeat != null)
        {
            assignedLegacySeat.Free();
            assignedLegacySeat = null;
        }

        hasPizza = false;
        ClearCarriedPizza();

        ChangeState(CustomerState.Paying);

        bool paid = counterService != null && counterService.ChargeCustomer(this);
        if (paid)
        {
            if (debugLogs || DebugConfig.Enabled)
                Debug.Log($"[CustomerAI] Paid money (id {_customerId}).", this);
        }
        else if (debugLogs)
        {
            Debug.LogWarning($"[CustomerAI] Customer {_customerId} could not find a money stack to pay into.", this);
        }
    }

    private void EnterExit()
    {
        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Leaving (id {_customerId}).", this);

        if (animator != null)
        {
            animator.SetBool("Eating", false);
            animator.SetBool("IsMoving", true);
            animator.SetTrigger("Leave");
        }

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = false;

        Transform targetExit = exitPoint != null ? exitPoint : spawnPoint;
        if (targetExit == null && CustomerSpawnManager.Instance != null)
            targetExit = CustomerSpawnManager.Instance.exitPoint;

        if (targetExit != null && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            if (!SetDestinationToTarget(targetExit.position))
            {
                if (debugLogs)
                    Debug.Log($"[CustomerAI] Exit path invalid for customer {_customerId}, despawning.", this);
                DespawnSelf();
                return;
            }

            ChangeState(CustomerState.Exit);
        }
        else
        {
            DespawnSelf();
        }
    }

    private void StartEatingFromExternalCall()
    {
        if (currentState == CustomerState.Eating)
            return;

        ChangeState(CustomerState.Eating);
        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetTrigger("Eat");
            animator.SetBool("Eating", true);
        }

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Started eating (id {_customerId}).", this);
    }

    private void SetupAgent()
    {
        if (agent == null)
            return;

        agent.speed = moveSpeed;
        agent.acceleration = acceleration;
        agent.stoppingDistance = stoppingDistance;
    }

    private bool HasReachedDestination()
    {
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return false;

        if (queueTarget != null && currentState == CustomerState.MovingToCounter)
            return Vector3.Distance(transform.position, queueTarget.position) <= agent.stoppingDistance + 0.6f;

        return !agent.pathPending
            && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
    }

    private void StopAtQueuePoint()
    {
        ChangeState(CustomerState.WaitingInQueue);

        if (queueTarget != null)
            PinAgent(queueTarget.position, queueTarget.rotation);

        if (animator != null)
            animator.SetBool("IsMoving", false);
    }

    /// <summary>
    /// Rigidly locks the agent to a world position/rotation every frame via NavMeshAgent.nextPosition,
    /// so crowd avoidance from other customers can never shove this (stationary) customer sideways —
    /// it still counts as a valid obstacle for everyone else's avoidance, it just cannot itself drift.
    /// </summary>
    private void PinAgent(Vector3 pos, Quaternion rot)
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.nextPosition = pos;
        }

        transform.position = pos;
        transform.rotation = rot;
    }

    private Transform GetSeatTarget()
    {
        if (assignedSeat != null)
            return assignedSeat.SeatPoint != null ? assignedSeat.SeatPoint : assignedSeat.transform;

        if (assignedLegacySeat != null)
            return assignedLegacySeat.sitPoint != null ? assignedLegacySeat.sitPoint : assignedLegacySeat.transform;

        return null;
    }

    private bool EnsureAgentOnNavMesh()
    {
        if (agent == null || !agent.isActiveAndEnabled)
            return false;

        if (agent.isOnNavMesh)
            return true;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 2f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            return true;
        }

        return false;
    }

    private bool SetDestinationToTarget(Vector3 destination)
    {
        if (agent == null || !agent.isActiveAndEnabled)
            return false;

        if (!EnsureAgentOnNavMesh())
            return false;

        NavMeshPath path = new NavMeshPath();
        if (!agent.CalculatePath(destination, path) || path.status != NavMeshPathStatus.PathComplete)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(destination, out hit, 1.5f, NavMesh.AllAreas)
                && agent.CalculatePath(hit.position, path)
                && path.status == NavMeshPathStatus.PathComplete)
            {
                agent.isStopped = false;
                agent.SetPath(path);
                return true;
            }

            return false;
        }

        agent.isStopped = false;
        agent.SetPath(path);
        return true;
    }

    private void ReleaseReservedSeat()
    {
        if (assignedSeat != null)
        {
            assignedSeat.ForceRelease();
            assignedSeat = null;
        }
        else if (assignedLegacySeat != null)
        {
            assignedLegacySeat.Free();
            assignedLegacySeat = null;
        }
    }

    private void ClearAssignedTablePizzaStack()
    {
        if (assignedTablePizzaStack != null)
        {
            assignedTablePizzaStack.currentCustomer = null;
            assignedTablePizzaStack.customerWaitingForFood = false;
            assignedTablePizzaStack = null;
        }
    }

    private Transform GetPizzaCarryPoint()
    {
        if (pizzaCarryPoint != null)
            return pizzaCarryPoint;

        GameObject carryPointObject = new GameObject("CustomerPizzaCarryPoint");
        pizzaCarryPoint = carryPointObject.transform;
        pizzaCarryPoint.SetParent(transform, false);
        pizzaCarryPoint.localPosition = new Vector3(0f, 2.1f, 0.55f);
        pizzaCarryPoint.localRotation = Quaternion.identity;
        return pizzaCarryPoint;
    }

    private void ClearCarriedPizza()
    {
        if (carriedPizza != null)
        {
            Destroy(carriedPizza);
            carriedPizza = null;
        }
    }

    private void PlacePizzaOnTable()
    {
        if (carriedPizza == null)
            return;

        if (assignedTablePizzaStack != null && assignedTablePizzaStack.CanAcceptPizza())
        {
            PizzaStackPoint stackPoint = assignedTablePizzaStack.tableStackPoint;
            if (stackPoint != null)
            {
                stackPoint.AddExistingPizza(carriedPizza);
                carriedPizza = null;
                assignedTablePizzaStack.customerWaitingForFood = false;
                if (debugLogs || DebugConfig.Enabled)
                    Debug.Log($"[CustomerAI] Placed pizza (id {_customerId}).", this);
                return;
            }
        }

        if (assignedLegacySeat != null)
        {
            GameObject pizzaToDestroy = carriedPizza;
            assignedLegacySeat.ShowPlacedPizza(carriedPizza);
            carriedPizza = null;
            if (pizzaToDestroy != null)
                Destroy(pizzaToDestroy);

            if (debugLogs || DebugConfig.Enabled)
                Debug.Log($"[CustomerAI] Placed pizza (id {_customerId}).", this);
            return;
        }

        if (assignedSeat != null && assignedTablePizzaStack != null && assignedTablePizzaStack.tableStackPoint != null)
        {
            assignedTablePizzaStack.tableStackPoint.AddExistingPizza(carriedPizza);
            carriedPizza = null;
            if (debugLogs || DebugConfig.Enabled)
                Debug.Log($"[CustomerAI] Placed pizza (id {_customerId}).", this);
            return;
        }

        if (debugLogs || DebugConfig.Enabled)
            Debug.LogWarning($"[CustomerAI] Could not place pizza on table for customer {_customerId}; dropping pizza.", this);

        ClearCarriedPizza();
    }

    private void LeaveCounterQueue()
    {
        if (!joinedCounterQueue || counterQueueManager == null)
            return;

        counterQueueManager.LeaveQueue(this);
        joinedCounterQueue = false;
        queueTarget = null;
    }

    public void DespawnSelf()
    {
        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[CustomerAI] Destroyed (id {_customerId}).", this);

        if (CustomerSpawnManager.Instance != null)
        {
            CustomerSpawnManager.Instance.DespawnCustomer(this);
        }
        else
        {
            SafeCleanupAndReset();
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        SafeCleanupAndReset();

        if (CustomerSpawnManager.Instance != null)
        {
            CustomerSpawnManager.Instance.OnCustomerDestroyed(this);
        }
    }
}
