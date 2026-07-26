using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PizzaServeZone : MonoBehaviour
{
    public CustomerAI customer; // Assign customer or leave empty if this is child of customer
    public TableSeat tableSeat; // Assign when this trigger is on a table service area
    public bool debugLogs;

    private string lastBlockReason;

    private void Awake()
    {
        Collider trigger = GetComponent<Collider>();
        trigger.isTrigger = true;

        if (customer == null)
            customer = GetComponentInParent<CustomerAI>();

        if (tableSeat == null)
            tableSeat = GetComponentInParent<TableSeat>();

        if (debugLogs)
            Debug.Log($"[{name}] Serve zone ready. Customer={customer}, TableSeat={tableSeat}", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryServe(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryServe(other);
    }

    private void TryServe(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        CustomerAI targetCustomer = customer != null ? customer : tableSeat != null ? tableSeat.CurrentCustomer : null;
        if (targetCustomer == null)
        {
            LogBlock("no waiting customer assigned/found");
            return;
        }

        if (!targetCustomer.IsWaitingForFood())
        {
            LogBlock($"customer not waiting for food. State={targetCustomer.currentState}");
            return;
        }

        PlayerPizzaStack playerStack = other.GetComponentInParent<PlayerPizzaStack>();
        if (playerStack != null)
        {
            if (!playerStack.HasPizza())
            {
                LogBlock("player has no pizza");
                return;
            }

            LogBlock(null);
            GameObject pizza = playerStack.RemovePizza(out GameObject servedPizzaPrefab);
            if (pizza != null)
                Destroy(pizza);

            targetCustomer.ReceiveFood(servedPizzaPrefab);

            if (debugLogs)
                Debug.Log($"[{name}] Pizza served to {targetCustomer.name}.", this);

            return;
        }

        PizzaStackManager legacyStack = other.GetComponentInParent<PizzaStackManager>();
        if (legacyStack == null || !legacyStack.HasPizza())
        {
            LogBlock(legacyStack == null ? "player has no pizza stack" : "player has no pizza");
            return;
        }

        LogBlock(null);
        if (legacyStack.TryRemovePizza(out GameObject legacyPizzaPrefab))
        {
            targetCustomer.ReceiveFood(legacyPizzaPrefab);
            if (debugLogs)
                Debug.Log($"[{name}] Pizza served to {targetCustomer.name}.", this);
        }
    }

    private void LogBlock(string reason)
    {
        if (!debugLogs || lastBlockReason == reason)
            return;

        lastBlockReason = reason;
        if (!string.IsNullOrEmpty(reason))
            Debug.Log($"[{name}] Serve blocked: {reason}", this);
    }
}
