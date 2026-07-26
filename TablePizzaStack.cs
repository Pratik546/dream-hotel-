using UnityEngine;

public class TablePizzaStack : MonoBehaviour
{
    // Table root needs this script. Assign tableStackPoint to the table PizzaStackPoint.
    public PizzaStackPoint tableStackPoint;
    public int requiredPizzaCount = 1;
    public bool customerWaitingForFood;
    public CustomerAI currentCustomer;

    public bool hasCustomerWaiting
    {
        get => customerWaitingForFood;
        set => customerWaitingForFood = value;
    }

    public bool CanAcceptPizza()
    {
        return tableStackPoint != null && tableStackPoint.Count < Mathf.Max(1, requiredPizzaCount);
    }

    public void AddPizzaToTable()
    {
        if (tableStackPoint != null)
            tableStackPoint.AddPizza();
    }

    public bool PlacePizzaFromPlayer(PlayerPizzaStack playerStack)
    {
        if (playerStack == null)
            return false;

        if (!playerStack.HasPizza())
            return false;

        if (tableStackPoint == null)
        {
            Debug.LogError("[TablePizzaStack] Table stack point missing!", this);
            return false;
        }

        GameObject carriedPizza = playerStack.RemovePizza();
        if (carriedPizza != null)
            Destroy(carriedPizza);

        tableStackPoint.AddPizza();
        Debug.Log("[TablePizzaStack] Pizza placed on table.", this);

        if (customerWaitingForFood && currentCustomer != null)
        {
            customerWaitingForFood = false;
            currentCustomer.ReceiveFood();
        }

        return true;
    }

    public void ClearTable()
    {
        if (tableStackPoint != null)
            tableStackPoint.Clear();

        customerWaitingForFood = false;
        currentCustomer = null;
    }
}
