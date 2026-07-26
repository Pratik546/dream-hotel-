using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PizzaStackPoint : MonoBehaviour
{
    public GameObject pizzaPrefab; // Assign pizza prefab in Inspector
    public float ySpacing = 0.08f;
    public float randomOffset = 0.015f;
    public float randomRotation = 4f;
    public bool enableBob = true;
    public float bobHeight = 0.03f;
    public float bobSpeed = 2f;
    public bool debugLogs;

    private readonly List<GameObject> pizzas = new List<GameObject>();
    private readonly List<GameObject> pizzaPrefabs = new List<GameObject>();
    private Vector3 startLocalPosition;

    public int Count
    {
        get
        {
            CleanupInvalidPizzas();
            return pizzas.Count;
        }
    }
    public GameObject PizzaPrefab => pizzaPrefab;

    private void Awake()
    {
        startLocalPosition = transform.localPosition;
        RegisterExistingPizzas();
    }

    private void Update()
    {
        CleanupInvalidPizzas();

        if (!enableBob || pizzas.Count == 0)
        {
            transform.localPosition = startLocalPosition;
            return;
        }

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.localPosition = startLocalPosition + Vector3.up * bob;
    }

    public void AddPizza()
    {
        AddPizza(pizzaPrefab);
    }

    public void AddPizza(GameObject sourcePizzaPrefab)
    {
        GameObject prefab = sourcePizzaPrefab != null ? sourcePizzaPrefab : pizzaPrefab;
        GameObject pizza = CreatePizzaObject(prefab);
        AddExistingPizza(pizza, sourcePizzaPrefab != null ? sourcePizzaPrefab : pizzaPrefab);

        if (debugLogs)
            Debug.Log($"[{name}] Pizza added. Count={Count}", this);
    }

    public void AddExistingPizza(GameObject pizza)
    {
        AddExistingPizza(pizza, pizzaPrefab);
    }

    public void AddExistingPizza(GameObject pizza, GameObject sourcePizzaPrefab)
    {
        if (pizza == null)
            return;

        Vector3 scale = pizza.transform.localScale;
        pizza.transform.SetParent(transform, false);
        pizza.transform.localScale = scale;
        pizzas.Add(pizza);
        pizzaPrefabs.Add(sourcePizzaPrefab != null ? sourcePizzaPrefab : pizzaPrefab);
        RebuildStack();
        StartCoroutine(PopScale(pizza.transform));
    }

    public bool HasPizza()
    {
        return Count > 0;
    }

    public void RemovePizza()
    {
        GameObject pizza = RemovePizzaAndReturn();
        if (pizza != null)
            Destroy(pizza);
    }

    public GameObject RemovePizzaAndReturn()
    {
        return RemovePizzaAndReturn(out _);
    }

    public GameObject RemovePizzaAndReturn(out GameObject sourcePizzaPrefab)
    {
        if (!HasPizza())
        {
            sourcePizzaPrefab = null;
            return null;
        }

        int lastIndex = pizzas.Count - 1;
        GameObject pizza = pizzas[lastIndex];
        sourcePizzaPrefab = pizzaPrefabs.Count > lastIndex ? pizzaPrefabs[lastIndex] : pizzaPrefab;

        pizzas.RemoveAt(lastIndex);
        if (pizzaPrefabs.Count > lastIndex)
            pizzaPrefabs.RemoveAt(lastIndex);

        RebuildStack();

        if (pizza != null)
            pizza.transform.SetParent(null, true);

        if (debugLogs)
            Debug.Log($"[{name}] Pizza removed. Count={Count}", this);

        return pizza;
    }

    public void RebuildStack()
    {
        CleanupInvalidPizzas();

        for (int i = 0; i < pizzas.Count; i++)
        {
            if (pizzas[i] == null)
                continue;

            pizzas[i].transform.localPosition = GetStackPosition(i);
            pizzas[i].transform.localRotation = GetStackRotation();
        }
    }

    public void Clear()
    {
        for (int i = pizzas.Count - 1; i >= 0; i--)
        {
            if (pizzas[i] != null)
                Destroy(pizzas[i]);
        }

        pizzas.Clear();
        pizzaPrefabs.Clear();

        if (debugLogs)
            Debug.Log($"[{name}] Stack cleared.", this);
    }

    private void RegisterExistingPizzas()
    {
        pizzas.Clear();
        pizzaPrefabs.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            GameObject child = transform.GetChild(i).gameObject;
            pizzas.Add(child);
            pizzaPrefabs.Add(pizzaPrefab);
        }

        if (pizzas.Count > 0)
            RebuildStack();

        if (debugLogs)
            Debug.Log($"[{name}] Registered existing pizzas. Count={Count}", this);
    }

    private void CleanupInvalidPizzas()
    {
        for (int i = pizzas.Count - 1; i >= 0; i--)
        {
            if (pizzas[i] != null && pizzas[i].transform.parent == transform)
                continue;

            pizzas.RemoveAt(i);

            if (pizzaPrefabs.Count > i)
                pizzaPrefabs.RemoveAt(i);
        }
    }

    private Vector3 GetStackPosition(int index)
    {
        float x = Random.Range(-randomOffset, randomOffset);
        float z = Random.Range(-randomOffset, randomOffset);
        return new Vector3(x, index * ySpacing, z);
    }

    private Quaternion GetStackRotation()
    {
        return Quaternion.Euler(0f, Random.Range(-randomRotation, randomRotation), 0f);
    }

    private GameObject CreatePizzaObject(GameObject sourcePizzaPrefab)
    {
        if (sourcePizzaPrefab != null)
            return Instantiate(sourcePizzaPrefab);

        GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        placeholder.name = "Pizza";
        placeholder.transform.localScale = new Vector3(0.4f, 0.05f, 0.4f);
        placeholder.GetComponent<Renderer>().material.color = new Color(1f, 0.5f, 0.2f);
        Destroy(placeholder.GetComponent<Collider>());
        return placeholder;
    }

    private IEnumerator PopScale(Transform target)
    {
        if (target == null)
            yield break;

        Vector3 finalScale = target.localScale;
        target.localScale = Vector3.zero;

        const float duration = 0.12f;
        float timer = 0f;

        while (timer < duration && target != null)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float pop = Mathf.Sin(t * Mathf.PI) * 0.15f;
            target.localScale = finalScale * (t + pop);
            yield return null;
        }

        if (target != null)
            target.localScale = finalScale;
    }
}
