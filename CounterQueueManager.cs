using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class CounterQueueManager : MonoBehaviour
{
    [Header("Queue Points")]
    public Transform[] queuePoints; // Element 0 is closest to the counter.

    [Header("Debug")]
    public bool debugLogs = true;

    private readonly List<CustomerAI> customers = new List<CustomerAI>();
    private readonly List<CustomerAI> holdingCustomers = new List<CustomerAI>();

    public bool HasSpace
    {
        get
        {
            Cleanup();
            return queuePoints != null && customers.Count < queuePoints.Length;
        }
    }

    public bool JoinQueue(CustomerAI customer)
    {
        if (customer == null || customers.Contains(customer) || !HasSpace)
            return false;

        customers.Add(customer);
        if (debugLogs)
            Debug.Log($"[CounterQueueManager] Customer joined queue. Count: {customers.Count}", this);
        UpdateQueuePositions();
        return true;
    }

    public void LeaveQueue(CustomerAI customer)
    {
        if (customers.Remove(customer))
        {
            if (debugLogs)
                Debug.Log($"[CounterQueueManager] Customer left queue. Count: {customers.Count}", this);
            UpdateQueuePositions();
        }
    }

    public bool IsFirst(CustomerAI customer)
    {
        Cleanup();
        return customers.Count > 0 && customers[0] == customer;
    }

    public Transform GetPointFor(CustomerAI customer)
    {
        int index = customers.IndexOf(customer);
        if (index < 0 || queuePoints == null || index >= queuePoints.Length)
            return null;

        return queuePoints[index];
    }

    public void UpdateQueuePositions()
    {
        Cleanup();

        if (debugLogs)
            Debug.Log($"[CounterQueueManager] Updating queue positions for {customers.Count} customers.", this);

        for (int i = 0; i < customers.Count; i++)
        {
            if (queuePoints == null || i >= queuePoints.Length)
                return;

            if (customers[i] != null)
                customers[i].SetCounterQueueTarget(queuePoints[i]);
        }
    }

    private void Cleanup()
    {
        for (int i = customers.Count - 1; i >= 0; i--)
        {
            if (customers[i] == null)
                customers.RemoveAt(i);
        }
    }

    /// <summary>
    /// Gives a customer who already has pizza but has no free seat yet a stable spot
    /// off to the side of the queue lane, so it stops occupying the front queue slot
    /// and blocking every customer behind it.
    /// </summary>
    public Vector3 GetHoldingPosition(CustomerAI customer)
    {
        holdingCustomers.RemoveAll(c => c == null);

        int index = holdingCustomers.IndexOf(customer);
        if (index < 0)
        {
            holdingCustomers.Add(customer);
            index = holdingCustomers.Count - 1;
        }

        Transform reference = queuePoints != null && queuePoints.Length > 0 ? queuePoints[0] : transform;
        Vector3 desired = reference.position + reference.right * (1.1f * (index + 1));

        NavMeshHit hit;
        if (NavMesh.SamplePosition(desired, out hit, 2f, NavMesh.AllAreas))
            return hit.position;

        return desired;
    }

    public void ReleaseHolding(CustomerAI customer)
    {
        holdingCustomers.Remove(customer);
    }
}
