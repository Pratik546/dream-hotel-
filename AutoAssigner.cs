using UnityEngine;

/// <summary>
/// Wires scene components at game start. Ensures `CustomerAI` and `GuestSpawner`
/// have sensible references (nearest counter, queue manager, table manager, etc.).
/// Attach this to any persistent manager GameObject or leave in the scene.
/// </summary>
public class AutoAssigner : MonoBehaviour
{
    [Header("Debug")]
    public bool debugLogs = true;

    private void Start()
    {
        AssignCustomerAI();
        AssignGuestSpawners();
    }

    private void AssignCustomerAI()
    {
        var customers = FindObjectsOfType<CustomerAI>();
        if (customers == null || customers.Length == 0) return;

        foreach (var c in customers)
        {
            if (c == null) continue;

            // Assign counter service if missing
            if (c.counterService == null)
            {
                var nearestCounter = FindNearest<PizzaCounterService>(c.transform.position);
                if (nearestCounter != null)
                {
                    c.counterService = nearestCounter;
                    if (debugLogs)
                        Debug.Log($"[AutoAssigner] Assigned nearest PizzaCounterService '{nearestCounter.gameObject.name}' to customer '{c.gameObject.name}'", c);
                }
            }

            // Assign counter queue manager if missing
            if (c.counterQueueManager == null)
            {
                var nearestQueue = FindNearest<CounterQueueManager>(c.transform.position);
                if (nearestQueue != null)
                {
                    c.counterQueueManager = nearestQueue;
                    if (debugLogs)
                        Debug.Log($"[AutoAssigner] Assigned nearest CounterQueueManager '{nearestQueue.gameObject.name}' to customer '{c.gameObject.name}'", c);
                }
            }

            // Assign table manager if missing
            if (c.tableManager == null)
            {
                var tm = TableManager.Instance != null ? TableManager.Instance : FindObjectOfType<TableManager>();
                if (tm != null)
                {
                    c.tableManager = tm;
                    if (debugLogs)
                        Debug.Log($"[AutoAssigner] Assigned TableManager to customer '{c.gameObject.name}'", c);
                }
            }
        }
    }

    private void AssignGuestSpawners()
    {
        var spawnManager = CustomerSpawnManager.Instance != null ? CustomerSpawnManager.Instance : FindObjectOfType<CustomerSpawnManager>();
        if (spawnManager != null)
        {
            spawnManager.DiscoverReferences();
            if (debugLogs)
                Debug.Log("[AutoAssigner] Called DiscoverReferences on CustomerSpawnManager", spawnManager);
        }

        var spawners = FindObjectsOfType<GuestSpawner>();
        if (spawners == null || spawners.Length == 0) return;

        foreach (var s in spawners)
        {
            if (s == null) continue;
            s.AssignNearest();
            if (debugLogs)
                Debug.Log($"[AutoAssigner] Called AssignNearest on GuestSpawner '{s.gameObject.name}'", s);
        }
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
}
