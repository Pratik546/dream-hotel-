using System.Collections.Generic;
using UnityEngine;

public class QueueManager : MonoBehaviour
{
    public Transform[] queuePoints;

    private readonly List<CustomerAI> customers = new List<CustomerAI>();

    public bool HasSpace => queuePoints != null && customers.Count < queuePoints.Length;

    public bool JoinQueue(CustomerAI customer)
    {
        if (customer == null || !HasSpace || customers.Contains(customer))
            return false;

        customers.Add(customer);
        UpdateQueuePositions();
        return true;
    }

    public void LeaveQueue(CustomerAI customer)
    {
        if (customers.Remove(customer))
            UpdateQueuePositions();
    }

    public bool IsFirst(CustomerAI customer)
    {
        CleanupNullCustomers();
        return customers.Count > 0 && customers[0] == customer;
    }

    public Transform GetPointFor(CustomerAI customer)
    {
        int index = customers.IndexOf(customer);
        if (index < 0 || queuePoints == null || index >= queuePoints.Length)
            return null;

        return queuePoints[index];
    }

    private void UpdateQueuePositions()
    {
        CleanupNullCustomers();

        for (int i = 0; i < customers.Count; i++)
        {
            if (queuePoints == null || i >= queuePoints.Length)
                return;

            if (customers[i] != null)
                customers[i].SetQueueTarget(queuePoints[i]);
        }
    }

    private void CleanupNullCustomers()
    {
        for (int i = customers.Count - 1; i >= 0; i--)
        {
            if (customers[i] == null)
                customers.RemoveAt(i);
        }
    }
}
