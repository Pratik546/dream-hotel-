using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central manager for customer spawning, active customer tracking, object pooling,
/// queue/seat capacity checks, and safe customer cleanup.
/// </summary>
public class CustomerSpawnManager : MonoBehaviour
{
    public static CustomerSpawnManager Instance { get; private set; }

    [Header("Customer Prefab")]
    public GameObject[] customerPrefabs;

    [Header("Spawn Locations")]
    [Tooltip("List of spawn points. If multiple, spawner will choose a free spawn point.")]
    public Transform[] spawnPoints;
    public Transform exitPoint;
    [Tooltip("Radius around a spawn point to check if it is currently occupied by a customer.")]
    public float spawnPointRadius = 1.2f;

    [Header("Scene References")]
    public CounterQueueManager counterQueueManager;
    public TableManager tableManager;
    public PizzaCounterService counterService;

    [Header("Spawn Limits & Delays")]
    [Tooltip("Maximum active customers allowed in the restaurant simultaneously.")]
    public int maxActiveCustomers = 8;

    [Tooltip("Minimum random spawn delay in seconds.")]
    public float minSpawnInterval = 1.0f;

    [Tooltip("Maximum random spawn delay in seconds.")]
    public float maxSpawnInterval = 4.0f;

    [Header("Object Pooling")]
    public bool usePooling = true;
    public int poolPrewarmCount = 8;

    [Header("Debug")]
    public bool debugLogs = true;

    private PlayerUpgradeStats playerUpgradeStats;
    private readonly List<CustomerAI> activeCustomers = new List<CustomerAI>();
    private readonly Queue<CustomerAI> customerPool = new Queue<CustomerAI>();
    private Coroutine spawnCoroutine;
    private Transform poolContainer;

    /// <summary>Number of currently active customers alive in the restaurant.</summary>
    public int ActiveCustomerCount
    {
        get
        {
            CleanupActiveCustomers();
            return activeCustomers.Count;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        GameObject containerObj = new GameObject("[CustomerPool]");
        containerObj.transform.SetParent(transform);
        poolContainer = containerObj.transform;
    }

    private void Start()
    {
        DiscoverReferences();
        playerUpgradeStats = FindFirstObjectByType<PlayerUpgradeStats>();
        PrewarmPool();
        StartSpawning();
    }

    /// <summary>Discovers scene references if not assigned in Inspector.</summary>
    public void DiscoverReferences()
    {
        if (counterQueueManager == null)
            counterQueueManager = FindFirstObjectByType<CounterQueueManager>();

        if (tableManager == null)
            tableManager = TableManager.Instance != null ? TableManager.Instance : FindFirstObjectByType<TableManager>();

        if (counterService == null)
            counterService = FindFirstObjectByType<PizzaCounterService>();
    }

    private void PrewarmPool()
    {
        if (!usePooling || customerPrefabs == null || customerPrefabs.Length == 0)
            return;

        for (int i = 0; i < poolPrewarmCount; i++)
        {
            CustomerAI customer = CreateNewCustomerInstance();
            if (customer != null)
            {
                customer.gameObject.SetActive(false);
                customer.transform.SetParent(poolContainer);
                customerPool.Enqueue(customer);
            }
        }
    }

    private CustomerAI CreateNewCustomerInstance()
    {
        if (customerPrefabs == null || customerPrefabs.Length == 0)
        {
            if (debugLogs)
                Debug.LogWarning("[CustomerSpawnManager] No customer prefabs assigned!", this);
            return null;
        }

        GameObject prefab = customerPrefabs[Random.Range(0, customerPrefabs.Length)];
        if (prefab == null)
        {
            if (debugLogs)
                Debug.LogWarning("[CustomerSpawnManager] Selected customer prefab entry is null!", this);
            return null;
        }

        GameObject go = Instantiate(prefab);
        CustomerAI customer = go.GetComponent<CustomerAI>();
        if (customer == null)
        {
            Debug.LogError($"[CustomerSpawnManager] Prefab '{prefab.name}' is missing CustomerAI component!", this);
            Destroy(go);
            return null;
        }

        return customer;
    }

    public void StartSpawning()
    {
        if (spawnCoroutine == null)
        {
            spawnCoroutine = StartCoroutine(SpawnLoopRoutine());
        }
    }

    public void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    private IEnumerator SpawnLoopRoutine()
    {
        // Initial delay for scene initialization
        yield return new WaitForSeconds(2f);

        while (true)
        {
            float waitDuration = Mathf.Max(2f, GetCurrentSpawnInterval());
            yield return new WaitForSeconds(waitDuration);

            TrySpawnCustomer();
        }
    }

    private float GetCurrentSpawnInterval()
    {
        int activeCount = Mathf.Max(0, ActiveCustomerCount);
        int upgradeScore = 0;

        if (playerUpgradeStats != null)
        {
            upgradeScore += Mathf.Max(0, playerUpgradeStats.GetLevel(0));
            upgradeScore += Mathf.Max(0, playerUpgradeStats.GetLevel(1));
            upgradeScore += Mathf.Max(0, playerUpgradeStats.GetLevel(2));
            upgradeScore += Mathf.Max(0, playerUpgradeStats.GetLevel(3));
            upgradeScore += Mathf.Max(0, playerUpgradeStats.GetLevel(4));
            upgradeScore += Mathf.Max(0, playerUpgradeStats.GetLevel(5));
        }

        float businessGrowth = Mathf.Clamp01(((float)upgradeScore / 24f) + ((float)activeCount / Mathf.Max(1, maxActiveCustomers)) * 0.35f);
        float interval = Mathf.Lerp(maxSpawnInterval, minSpawnInterval, businessGrowth);
        return Mathf.Clamp(interval, minSpawnInterval, maxSpawnInterval);
    }

    private bool IsSpawnPointFree(Transform spawnPoint)
    {
        if (spawnPoint == null)
            return false;

        foreach (CustomerAI customer in activeCustomers)
        {
            if (customer == null || !customer.gameObject.activeInHierarchy)
                continue;

            if (Vector3.Distance(customer.transform.position, spawnPoint.position) < spawnPointRadius)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Checks all conditions (max count, free spawn point, queue capacity, seat capacity)
    /// and spawns a customer if all conditions pass.
    /// </summary>
    public bool TrySpawnCustomer()
    {
        CleanupActiveCustomers();

        // 1. Max active customers check
        if (activeCustomers.Count >= maxActiveCustomers)
        {
            if (debugLogs)
                Debug.Log($"[CustomerSpawnManager] Spawn blocked: Reached active limit ({activeCustomers.Count}/{maxActiveCustomers}).", this);
            return false;
        }

        // 2. Queue protection check
        if (counterQueueManager != null && !counterQueueManager.HasSpace)
        {
            if (debugLogs)
                Debug.Log("[CustomerSpawnManager] Spawn blocked: Queue is full.", this);
            return false;
        }

        // 3. Seat availability check (if queue is full or no seats available)
        if (tableManager != null && !tableManager.HasAvailableSeat() && (counterQueueManager != null && !counterQueueManager.HasSpace))
        {
            if (debugLogs)
                Debug.Log("[CustomerSpawnManager] Spawn blocked: No available seats and queue is full.", this);
            return false;
        }

        // 4. Free spawn point check
        Transform freeSpawnPoint = GetFreeSpawnPoint();
        if (freeSpawnPoint == null)
        {
            if (debugLogs)
                Debug.Log("[CustomerSpawnManager] Spawn blocked: All spawn points are occupied.", this);
            return false;
        }

        // Spawn customer
        SpawnCustomerAt(freeSpawnPoint);
        return true;
    }

    private Transform GetFreeSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            return null;
        }

        List<Transform> freeCandidates = new List<Transform>();

        foreach (Transform sp in spawnPoints)
        {
            if (sp == null)
                continue;

            if (IsSpawnPointFree(sp))
                freeCandidates.Add(sp);
        }

        if (freeCandidates.Count == 0)
            return null;

        return freeCandidates[Random.Range(0, freeCandidates.Count)];
    }

    private void SpawnCustomerAt(Transform spawnPoint)
    {
        CustomerAI customer = GetCustomerFromPool(spawnPoint.position, spawnPoint.rotation);
        if (customer == null)
            return;

        activeCustomers.Add(customer);

        // Assign references
        customer.counterQueueManager = counterQueueManager;
        customer.tableManager = tableManager;
        customer.counterService = counterService;
        customer.exitPoint = exitPoint != null ? exitPoint : spawnPoint;

        // Initialize state
        customer.InitAndStart(spawnPoint);

        if (debugLogs)
            Debug.Log($"[CustomerSpawnManager] Spawned customer '{customer.name}'. Active count: {activeCustomers.Count}/{maxActiveCustomers}.", customer);
    }

    private CustomerAI GetCustomerFromPool(Vector3 position, Quaternion rotation)
    {
        CustomerAI customer = null;

        if (usePooling)
        {
            while (customerPool.Count > 0)
            {
                customer = customerPool.Dequeue();
                if (customer != null) break;
            }
        }

        if (customer == null)
        {
            customer = CreateNewCustomerInstance();
            if (customer == null) return null;
        }

        customer.transform.SetParent(null);
        customer.transform.position = position;
        customer.transform.rotation = rotation;
        customer.gameObject.SetActive(true);

        return customer;
    }

    /// <summary>
    /// Safely cleans up, releases all reservations, and returns the customer to the pool or destroys it.
    /// </summary>
    public void DespawnCustomer(CustomerAI customer)
    {
        if (customer == null) return;

        // Perform safe cleanup
        customer.SafeCleanupAndReset();

        if (activeCustomers.Contains(customer))
        {
            activeCustomers.Remove(customer);
        }

        if (debugLogs)
            Debug.Log($"[CustomerSpawnManager] Despawned customer '{customer.name}'. Remaining active: {activeCustomers.Count}/{maxActiveCustomers}.", this);

        if (usePooling)
        {
            customer.gameObject.SetActive(false);
            customer.transform.SetParent(poolContainer);
            customerPool.Enqueue(customer);
        }
        else
        {
            Destroy(customer.gameObject);
        }
    }

    /// <summary>
    /// Event handler if customer object is destroyed unexpectedly outside the pool.
    /// </summary>
    public void OnCustomerDestroyed(CustomerAI customer)
    {
        if (customer != null && activeCustomers.Contains(customer))
        {
            activeCustomers.Remove(customer);
            if (debugLogs)
                Debug.Log($"[CustomerSpawnManager] External destroy recorded for '{customer.name}'. Remaining active: {activeCustomers.Count}/{maxActiveCustomers}.", this);
        }
    }

    private void CleanupActiveCustomers()
    {
        for (int i = activeCustomers.Count - 1; i >= 0; i--)
        {
            if (activeCustomers[i] == null || !activeCustomers[i].gameObject.activeInHierarchy)
            {
                activeCustomers.RemoveAt(i);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
