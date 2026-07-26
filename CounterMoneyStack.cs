using UnityEngine;

/// <summary>
/// Companion to MoneyStack that handles automatic collection for the counter.
/// MoneyStack (from RestaurantSystems) handles the bundles; this handles auto-collection.
/// </summary>
public class CounterMoneyStack : MonoBehaviour
{
    [Header("Stack Reference")]
    [SerializeField] private MoneyStack moneyStack;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private void Awake()
    {
        if (moneyStack == null)
            moneyStack = GetComponent<MoneyStack>();

        if (moneyStack == null)
        {
            moneyStack = FindFirstObjectByType<MoneyStack>();
        }

        if (moneyStack == null)
        {
            if (debugLogs)
                Debug.LogWarning("[CounterMoneyStack] No MoneyStack component found on this or parent GameObject!", this);
        }
    }

    /// <summary>Add cash to the counter stack (called when customer pays).</summary>
    public void ReceiveCash(int amount)
    {
        if (moneyStack != null)
        {
            moneyStack.AddMoney(amount);
            if (debugLogs)
                Debug.Log($"[CounterMoneyStack] Received ${amount}. Stack = {moneyStack.BundleCount} bundles", this);
        }
    }

    /// <summary>Public access to underlying MoneyStack for advanced usage.</summary>
    public MoneyStack GetMoneyStack()
    {
        if (moneyStack == null)
            moneyStack = FindFirstObjectByType<MoneyStack>();

        return moneyStack;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (moneyStack != null)
        {
            Gizmos.color = new Color(0, 1, 1, 0.5f);
            Gizmos.DrawWireSphere(moneyStack.transform.position, 1.5f);
        }
    }
#endif
}
