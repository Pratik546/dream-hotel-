using UnityEngine;

public class TableSeat : MonoBehaviour
{
    [Header("Seat Setup")]
    public Transform sitPoint; // Assign the point where the customer should stand/sit
    public Transform orderBubblePoint; // Assign a child transform above the customer
    public GameObject orderBubble; // Assign order bubble prefab or object
    public Transform pizzaPlacePoint; // Optional point on table where delivered pizza appears
    public GameObject placedPizzaPrefab; // Optional table pizza visual
    public Transform cashSpawnPoint; // Assign where cash appears after eating
    public MoneyStack moneyStack; // Assign table MoneyStack. Customer rewards accumulate here.
    [Header("Locking")]
    public bool isLocked = false; // When true, this seat cannot be reserved/used until unlocked

    public bool isOccupied { get; private set; }
    private CustomerAI currentCustomer;
    private GameObject activeOrderBubble;
    private GameObject activePlacedPizza;

    public CustomerAI CurrentCustomer => currentCustomer;

    public bool Reserve(CustomerAI customer)
    {
        if (isOccupied || isLocked)
            return false;

        isOccupied = true;
        currentCustomer = customer;
        return true;
    }

    public void Free()
    {
        isOccupied = false;
        currentCustomer = null;
        HideOrderBubble();
        ClearPlacedPizza();
    }

    /// <summary>Lock this table seat so it cannot be reserved/used.</summary>
    public void Lock()
    {
        isLocked = true;
    }

    /// <summary>Unlock this table seat so it becomes available again.</summary>
    public void Unlock()
    {
        isLocked = false;
    }

    public void ShowOrderBubble()
    {
        if (orderBubble == null)
            return;

        if (activeOrderBubble == null && !orderBubble.scene.IsValid())
        {
            Transform point = orderBubblePoint != null ? orderBubblePoint : transform;
            activeOrderBubble = Instantiate(orderBubble, point.position, point.rotation, point);
        }
        else
        {
            activeOrderBubble = orderBubble;
            if (orderBubblePoint != null)
            {
                activeOrderBubble.transform.position = orderBubblePoint.position;
                activeOrderBubble.transform.rotation = orderBubblePoint.rotation;
            }
        }

        activeOrderBubble.SetActive(true);
    }

    public void HideOrderBubble()
    {
        if (activeOrderBubble != null)
            activeOrderBubble.SetActive(false);
    }

    public void SpawnCash()
    {
        SpawnCash(TableManager.Instance != null ? TableManager.Instance.defaultCashAmount : 20);
    }

    public void SpawnCash(int amount)
    {
        // Try to use MoneyStack first (new system)
        if (moneyStack != null)
        {
            moneyStack.AddMoney(amount);
            return;
        }

        // Fallback to legacy cash prefab if no MoneyStack
        if (cashSpawnPoint == null)
            return;

        GameObject cashPrefab = TableManager.Instance != null ? TableManager.Instance.cashPrefab : null;
        if (cashPrefab == null)
            return;

        GameObject cash = Instantiate(cashPrefab, cashSpawnPoint.position, Quaternion.identity);
        CashPickup pickup = cash.GetComponent<CashPickup>();
        if (pickup != null)
            pickup.cashAmount = amount;
    }

    public void ShowPlacedPizza(GameObject pizzaObjectOrPrefab)
    {
        ClearPlacedPizza();

        if (pizzaObjectOrPrefab == null)
            return;

        Transform point = pizzaPlacePoint != null ? pizzaPlacePoint : transform;

        if (pizzaObjectOrPrefab.scene.IsValid())
        {
            pizzaObjectOrPrefab.transform.SetParent(point, false);
            pizzaObjectOrPrefab.transform.localPosition = Vector3.zero;
            pizzaObjectOrPrefab.transform.localRotation = Quaternion.identity;
            activePlacedPizza = pizzaObjectOrPrefab;
            return;
        }

        GameObject prefab = placedPizzaPrefab != null ? placedPizzaPrefab : pizzaObjectOrPrefab;
        activePlacedPizza = Instantiate(prefab, point.position, point.rotation, point);
    }

    public void ClearPlacedPizza()
    {
        if (activePlacedPizza != null)
            Destroy(activePlacedPizza);
    }
}
