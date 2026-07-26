using UnityEngine;
using DreamHotel.MoneyStackSystem;

public class PizzaCounterService : MonoBehaviour
{
    public PizzaStackPoint counterPizzaStack; // Assign counter PizzaStackPoint.
    public MoneyStack counterMoneyStack; // Optional direct MoneyStack reference for the counter.
    public EconomyManager economyManager; // Assign EconomyManager or leave empty to auto-find.
    public int pizzaPrice = 10;
    public bool debugLogs = true;

    private MoneyStack _cachedTargetStack;
    private bool _dispensing;

    private void Awake()
    {
        if (economyManager == null)
            economyManager = EconomyManager.Instance != null ? EconomyManager.Instance : FindFirstObjectByType<EconomyManager>();

        if (counterPizzaStack == null)
            Debug.LogWarning("[PizzaCounterService] counterPizzaStack is not assigned - will search the scene on first sale.", this);
        if (counterMoneyStack == null)
            Debug.LogWarning("[PizzaCounterService] counterMoneyStack is not assigned - will search the scene on first sale.", this);
        if (economyManager == null)
            Debug.LogWarning("[PizzaCounterService] No EconomyManager found - cash-only fallback payments will silently do nothing.", this);
    }

    // Helper: find nearest component of type T to this object
    private T FindNearest<T>(Vector3 pos) where T : Component
    {
        T[] all = FindObjectsByType<T>(FindObjectsSortMode.None);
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

    public bool CanServePizza()
    {
        return counterPizzaStack != null && counterPizzaStack.HasPizza();
    }

    /// <summary>
    /// Atomically hands one pizza from the counter stack to a customer. Does not charge
    /// money — payment happens later, in the customer's Paying state (see ChargeCustomer).
    /// Guarded against re-entrant calls so two customers can never claim the same pizza.
    /// </summary>
    public bool ServePizzaToCustomer(CustomerAI customer)
    {
        if (_dispensing)
        {
            if (debugLogs)
                Debug.LogWarning("[PizzaCounterService] Serve blocked: already dispensing a pizza this call.", this);
            return false;
        }

        _dispensing = true;
        try
        {
            // Ensure we have a Pizza stack reference
            if (counterPizzaStack == null)
            {
                // Try to find a nearby PizzaStackPoint automatically
                counterPizzaStack = FindNearest<PizzaStackPoint>(transform.position);
                if (debugLogs)
                    Debug.LogWarning($"[PizzaCounterService] counterPizzaStack was null; auto-found: {(counterPizzaStack != null ? counterPizzaStack.gameObject.name : "null")}", this);
            }

            if (counterPizzaStack == null)
            {
                if (debugLogs)
                    Debug.LogWarning("[PizzaCounterService] Counter Pizza Stack is not assigned and could not be found.", this);

                return false;
            }

            if (!counterPizzaStack.HasPizza())
            {
                if (debugLogs)
                    Debug.Log("[PizzaCounterService] No pizza available on counter stack.", this);

                return false;
            }

            int beforeCount = counterPizzaStack.Count;
            GameObject pizzaVisual = counterPizzaStack.RemovePizzaAndReturn(out GameObject pizzaPrefab);
            int afterCount = counterPizzaStack.Count;

            if (debugLogs)
                Debug.Log($"[PizzaCounterService] Removed pizza from counter: before={beforeCount}, after={afterCount}", this);

            if (customer != null)
                customer.TakePizzaFromCounter(pizzaVisual, pizzaPrefab);
            else if (pizzaVisual != null)
                Destroy(pizzaVisual);

            return true;
        }
        finally
        {
            _dispensing = false;
        }
    }

    private MoneyStack ResolveTargetMoneyStack()
    {
        if (_cachedTargetStack != null)
            return _cachedTargetStack;

        if (counterMoneyStack != null)
        {
            _cachedTargetStack = counterMoneyStack;
        }
        else
        {
            CounterMoneyStack counterStack = FindFirstObjectByType<CounterMoneyStack>();
            _cachedTargetStack = counterStack != null ? counterStack.GetMoneyStack() : null;
        }

        if (_cachedTargetStack == null)
            _cachedTargetStack = FindFirstObjectByType<MoneyStack>();

        // Fallback: create a MoneyStack child on this counter so payments always have a physical target.
        if (_cachedTargetStack == null)
        {
            GameObject autoStackObj = new GameObject("AutoMoneyStack");
            autoStackObj.transform.SetParent(this.transform, false);
            autoStackObj.transform.localPosition = Vector3.zero;
            MoneyStack auto = autoStackObj.AddComponent<MoneyStack>();
            _cachedTargetStack = auto;
            if (debugLogs)
                Debug.LogWarning("[PizzaCounterService] No MoneyStack found; created fallback AutoMoneyStack on counter.", this);
        }

        return _cachedTargetStack;
    }

    /// <summary>
    /// Called from the customer's Paying state (after eating). Spawns a money bundle that
    /// flies to the counter's MoneyStack; EconomyManager is only credited once the player
    /// physically walks over and collects it (see MoneyCollector). Never adds cash directly.
    /// </summary>
    public bool ChargeCustomer(CustomerAI customer)
    {
        MoneyStack targetStack = ResolveTargetMoneyStack();

        if (customer == null || targetStack == null)
        {
            if (debugLogs)
                Debug.LogWarning("[PizzaCounterService] No money stack available for payment; money will remain pending until the player collects from a configured stack.", this);
            return false;
        }

        CustomerPayment payment = customer.GetComponent<CustomerPayment>();
        if (payment == null)
            payment = customer.gameObject.AddComponent<CustomerPayment>();

        payment.Pay(targetStack, pizzaPrice);

        if (debugLogs)
            Debug.Log($"[PizzaCounterService] Triggered payment spawn: ${pizzaPrice} to {targetStack.gameObject.name}", this);

        return true;
    }
}
