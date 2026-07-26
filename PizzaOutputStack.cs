using System.Collections.Generic;
using UnityEngine;

public class PizzaOutputStack : MonoBehaviour
{
    public Transform stackOrigin;
    public float verticalSpacing = 0.08f;
    public PizzaGenerator generator;

    private readonly List<GameObject> pizzas = new List<GameObject>();

    public int Count
    {
        get
        {
            CleanupInvalidPizzas();
            return pizzas.Count;
        }
    }

    public Transform StackOrigin => stackOrigin != null ? stackOrigin : transform;

    private void Awake()
    {
        if (stackOrigin == null)
            stackOrigin = transform;

        RegisterExistingChildren();
    }

    public bool HasPizza()
    {
        return Count > 0;
    }

    public void AddExistingPizza(GameObject pizza)
    {
        if (pizza == null)
            return;

        Transform origin = StackOrigin;
        Vector3 scale = pizza.transform.localScale;
        pizza.transform.SetParent(origin, false);
        pizza.transform.localScale = scale;
        pizzas.Add(pizza);
        RebuildStack();
        NotifyGenerator();
    }

    public GameObject RemoveTopPizza()
    {
        if (!HasPizza())
            return null;

        int index = pizzas.Count - 1;
        GameObject pizza = pizzas[index];
        pizzas.RemoveAt(index);

        if (pizza != null)
            pizza.transform.SetParent(null, true);

        RebuildStack();
        NotifyGenerator();
        return pizza;
    }

    public void RebuildStack()
    {
        CleanupInvalidPizzas();

        for (int i = 0; i < pizzas.Count; i++)
        {
            if (pizzas[i] == null)
                continue;

            pizzas[i].transform.localPosition = Vector3.up * (i * verticalSpacing);
            pizzas[i].transform.localRotation = Quaternion.identity;
        }
    }

    public void NotifyGenerator()
    {
        if (generator != null)
            generator.NotifyOutputChanged();
    }

    private void RegisterExistingChildren()
    {
        pizzas.Clear();
        Transform origin = StackOrigin;

        for (int i = 0; i < origin.childCount; i++)
            pizzas.Add(origin.GetChild(i).gameObject);

        RebuildStack();
    }

    private void CleanupInvalidPizzas()
    {
        Transform origin = StackOrigin;

        for (int i = pizzas.Count - 1; i >= 0; i--)
        {
            if (pizzas[i] != null && pizzas[i].transform.parent == origin)
                continue;

            pizzas.RemoveAt(i);
        }
    }
}
