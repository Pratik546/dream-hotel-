using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PizzaStackManager : MonoBehaviour
{
    [Header("Stack Setup")]
    public Transform stackPoint; // Assign an empty child transform above the player head
    public GameObject pizzaPrefab; // Assign a pizza prefab or use placeholder cylinder
    public int maxCarryCapacity = 3;
    public float verticalSpacing = 0.15f;
    public bool debugLogs;

    private readonly List<GameObject> pizzaStack = new List<GameObject>();
    private readonly List<GameObject> pizzaPrefabStack = new List<GameObject>();
    private PlayerController playerController;

    public int CurrentCount => pizzaStack.Count;
    public bool IsFull => CurrentCount >= maxCarryCapacity;
    public bool CanAddPizza()
    {
        bool canAdd = !IsFull;
        if (debugLogs && !canAdd)
            Debug.Log($"[{name}] Legacy pizza stack full. Count={CurrentCount}/{maxCarryCapacity}", this);

        return canAdd;
    }

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        UpdateCarryState();
    }

    public bool AddPizza()
    {
        return AddPizza(pizzaPrefab);
    }

    public bool AddPizza(GameObject sourcePizzaPrefab)
    {
        if (IsFull)
            return false;

        if (stackPoint == null)
        {
            Debug.LogWarning("PizzaStackManager requires a StackPoint transform.");
            return false;
        }

        GameObject pizza = CreatePizzaObject(sourcePizzaPrefab);
        pizza.transform.SetParent(stackPoint, false);
        pizza.transform.localPosition = Vector3.up * (verticalSpacing * pizzaStack.Count);
        pizza.transform.localRotation = Quaternion.identity;
        pizza.SetActive(true);

        pizzaStack.Add(pizza);
        pizzaPrefabStack.Add(sourcePizzaPrefab != null ? sourcePizzaPrefab : pizzaPrefab);
        UpdateStackVisuals();
        UpdateCarryState();

        if (debugLogs)
            Debug.Log($"[{name}] Legacy pizza added. Count={CurrentCount}/{maxCarryCapacity}", this);

        return true;
    }

    public bool RemovePizza()
    {
        return TryRemovePizza(out _);
    }

    public bool TryRemovePizza(out GameObject removedPizzaPrefab)
    {
        if (pizzaStack.Count == 0)
        {
            removedPizzaPrefab = null;
            return false;
        }

        int lastIndex = pizzaStack.Count - 1;
        GameObject pizza = pizzaStack[lastIndex];
        removedPizzaPrefab = pizzaPrefabStack.Count > lastIndex ? pizzaPrefabStack[lastIndex] : pizzaPrefab;

        pizzaStack.RemoveAt(lastIndex);
        if (pizzaPrefabStack.Count > lastIndex)
            pizzaPrefabStack.RemoveAt(lastIndex);

        Destroy(pizza);
        UpdateStackVisuals();
        UpdateCarryState();

        if (debugLogs)
            Debug.Log($"[{name}] Legacy pizza removed. Count={CurrentCount}/{maxCarryCapacity}", this);

        return true;
    }

    public bool HasPizza()
    {
        return pizzaStack.Count > 0;
    }

    private GameObject CreatePizzaObject(GameObject sourcePizzaPrefab)
    {
        GameObject prefab = sourcePizzaPrefab != null ? sourcePizzaPrefab : pizzaPrefab;
        if (prefab != null)
            return Instantiate(prefab);

        GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        placeholder.name = "PizzaPiece";
        placeholder.transform.localScale = new Vector3(0.4f, 0.05f, 0.4f);
        placeholder.GetComponent<Renderer>().material.color = new Color(1f, 0.5f, 0.2f);
        Destroy(placeholder.GetComponent<Collider>());
        return placeholder;
    }

    private void UpdateStackVisuals()
    {
        for (int i = 0; i < pizzaStack.Count; i++)
        {
            if (pizzaStack[i] == null)
                continue;

            pizzaStack[i].transform.localPosition = Vector3.up * (verticalSpacing * i);
            pizzaStack[i].transform.localRotation = Quaternion.identity;
        }
    }

    private void UpdateCarryState()
    {
        if (playerController != null)
            playerController.SetCarrying(HasPizza());
    }
}
