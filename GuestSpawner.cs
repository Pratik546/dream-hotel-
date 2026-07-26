using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bridge / Wrapper script for scene compatibility.
/// Configures and synchronizes with the central CustomerSpawnManager.
/// </summary>
public class GuestSpawner : MonoBehaviour
{
    public GameObject[] guestPrefabs;
    public Transform spawnPoint;
    public QueueManager queueManager;
    public CounterQueueManager counterQueueManager;
    public PizzaCounterService counterService;
    public Transform[] queuePoints;
    public Transform[] tablePoints;
    public Transform exitPoint;

    [Header("Debug")]
    public bool debugLogs = true;

    public float spawnInterval = 3f;
    public bool useMaxGuestLimit = true;
    public int maxGuests = 8;

    private void Start()
    {
        AssignNearest();
        EnsureSpawnManager();
    }

    /// <summary>
    /// Ensures CustomerSpawnManager is present and properly initialized with this spawner's setup.
    /// </summary>
    public void EnsureSpawnManager()
    {
        if (CustomerSpawnManager.Instance == null)
        {
            GameObject managerObj = new GameObject("CustomerSpawnManager");
            CustomerSpawnManager manager = managerObj.AddComponent<CustomerSpawnManager>();

            manager.customerPrefabs = guestPrefabs;
            manager.spawnPoints = spawnPoint != null ? new Transform[] { spawnPoint } : new Transform[] { transform };
            manager.exitPoint = exitPoint;
            manager.counterQueueManager = counterQueueManager;
            manager.counterService = counterService;
            manager.maxActiveCustomers = useMaxGuestLimit ? maxGuests : 8;
            manager.minSpawnInterval = 1.0f;
            manager.maxSpawnInterval = 3.0f;
            manager.debugLogs = debugLogs;
        }
        else
        {
            CustomerSpawnManager manager = CustomerSpawnManager.Instance;

            if ((manager.customerPrefabs == null || manager.customerPrefabs.Length == 0) && guestPrefabs != null && guestPrefabs.Length > 0)
                manager.customerPrefabs = guestPrefabs;

            if ((manager.spawnPoints == null || manager.spawnPoints.Length == 0) && spawnPoint != null)
                manager.spawnPoints = new Transform[] { spawnPoint };

            if (manager.exitPoint == null && exitPoint != null)
                manager.exitPoint = exitPoint;

            if (manager.counterQueueManager == null && counterQueueManager != null)
                manager.counterQueueManager = counterQueueManager;

            if (manager.counterService == null && counterService != null)
                manager.counterService = counterService;

            if (useMaxGuestLimit && maxGuests > 0)
                manager.maxActiveCustomers = maxGuests;

            manager.debugLogs = debugLogs;
        }
    }

    public void AssignNearest()
    {
        if (queueManager == null)
            queueManager = FindFirstObjectByType<QueueManager>();

        if (counterQueueManager == null)
            counterQueueManager = FindFirstObjectByType<CounterQueueManager>();

        if (counterService == null)
            counterService = FindFirstObjectByType<PizzaCounterService>();

        if (counterQueueManager == null)
            counterQueueManager = FindNearest<CounterQueueManager>(spawnPoint != null ? spawnPoint.position : transform.position,
                (CounterQueueManager m) => m != null && m.queuePoints != null && m.queuePoints.Length > 0 && HasAnyNonNull(m.queuePoints));

        if (counterService == null)
            counterService = FindNearest<PizzaCounterService>(spawnPoint != null ? spawnPoint.position : transform.position);

        if (counterQueueManager == null && debugLogs)
            Debug.LogWarning("[GuestSpawner] No CounterQueueManager with valid queue points found near spawner.", this);

        if (counterService == null && debugLogs)
            Debug.LogWarning("[GuestSpawner] No PizzaCounterService found near spawner.", this);
    }

    private T FindNearest<T>(Vector3 pos) where T : Component
    {
        T[] all = FindObjectsOfType<T>();
        if (all == null || all.Length == 0) return null;

        T best = null;
        float bestDist = float.MaxValue;

        foreach (var c in all)
        {
            if (c == null) continue;
            float d = Vector3.Distance(pos, c.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }

        return best;
    }

    private T FindNearest<T>(Vector3 pos, System.Func<T, bool> predicate) where T : Component
    {
        T[] all = FindObjectsOfType<T>();
        if (all == null || all.Length == 0) return null;

        T best = null;
        float bestDist = float.MaxValue;

        foreach (var c in all)
        {
            if (c == null) continue;
            if (predicate != null && !predicate(c)) continue;
            float d = Vector3.Distance(pos, c.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }

        return best;
    }

    private bool HasAnyNonNull(Transform[] arr)
    {
        if (arr == null) return false;
        for (int i = 0; i < arr.Length; i++)
            if (arr[i] != null) return true;
        return false;
    }
}
