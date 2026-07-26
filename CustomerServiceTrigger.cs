using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CustomerServiceTrigger : MonoBehaviour
{
    public CustomerAI customer;
    public TableSeat tableSeat; // Assign this when the trigger is on a table/service area
    public PizzaStackManager stackManager;

    private void Start()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        if (customer == null)
            customer = GetComponentInParent<CustomerAI>();

        if (tableSeat == null)
            tableSeat = GetComponentInParent<TableSeat>();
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
            return;

        if (!targetCustomer.IsWaitingForFood())
            return;

        PlayerPizzaStack playerPizzaStack = other.GetComponentInParent<PlayerPizzaStack>();
        if (playerPizzaStack != null)
        {
            if (!playerPizzaStack.HasPizza())
                return;

            GameObject pizza = playerPizzaStack.RemovePizza(out GameObject servedPizzaPrefab);
            if (pizza != null)
                Destroy(pizza);

            targetCustomer.ReceiveFood(servedPizzaPrefab);
            return;
        }

        if (stackManager == null)
            stackManager = other.GetComponentInParent<PizzaStackManager>();

        if (stackManager != null && stackManager.HasPizza() && stackManager.TryRemovePizza(out GameObject fallbackPizzaPrefab))
            targetCustomer.ReceiveFood(fallbackPizzaPrefab);
    }
}
