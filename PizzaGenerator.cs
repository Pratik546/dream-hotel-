using System.Collections;
using UnityEngine;

public class PizzaGenerator : MonoBehaviour
{
    public PizzaOutputStack outputStack;
    public Transform generatorSpawnPoint;
    public GameObject pizzaPrefab;
    public int maxOutputCount = 5;
    public float productionDelay = 1f;
    public float transferDuration = 0.2f;
    public bool animateToOutput = true;
    public bool isProducing;
    public bool autoProduce = true;
    public bool debugLogs = true;

    private Coroutine productionRoutine;
    private bool loggedFull;

    private void Awake()
    {
        if (generatorSpawnPoint == null)
            generatorSpawnPoint = transform;

        if (outputStack == null)
            outputStack = GetComponentInChildren<PizzaOutputStack>();

        if (outputStack != null && outputStack.generator == null)
            outputStack.generator = this;
    }

    private void Start()
    {
        TryStartProduction();
    }

    public void NotifyOutputChanged()
    {
        TryStartProduction();
    }

    private void TryStartProduction()
    {
        if (!autoProduce || isProducing || productionRoutine != null)
            return;

        if (outputStack == null)
        {
            if (debugLogs)
                Debug.LogWarning("[PizzaGenerator] Output stack missing.", this);

            return;
        }

        if (outputStack.Count >= maxOutputCount)
        {
            if (debugLogs && !loggedFull)
                Debug.Log("[PizzaGenerator] Output full. Production stopped.", this);

            loggedFull = true;
            return;
        }

        loggedFull = false;
        productionRoutine = StartCoroutine(ProduceRoutine());
    }

    private IEnumerator ProduceRoutine()
    {
        isProducing = true;

        if (debugLogs)
            Debug.Log("[PizzaGenerator] Started producing.", this);

        yield return new WaitForSeconds(productionDelay);

        if (outputStack == null || outputStack.Count >= maxOutputCount)
        {
            isProducing = false;
            productionRoutine = null;
            TryStartProduction();
            yield break;
        }

        GameObject pizza = CreatePizza();
        if (pizza == null)
        {
            isProducing = false;
            productionRoutine = null;
            yield break;
        }

        if (animateToOutput)
            yield return MovePizzaToOutput(pizza);

        outputStack.AddExistingPizza(pizza);

        if (debugLogs)
            Debug.Log("[PizzaGenerator] Pizza moved from generator to output stack.", this);

        isProducing = false;
        productionRoutine = null;
        TryStartProduction();
    }

    private GameObject CreatePizza()
    {
        if (pizzaPrefab == null)
            return null;

        Transform spawn = generatorSpawnPoint != null ? generatorSpawnPoint : transform;
        return Instantiate(pizzaPrefab, spawn.position, spawn.rotation);
    }

    private IEnumerator MovePizzaToOutput(GameObject pizza)
    {
        if (pizza == null || outputStack == null)
            yield break;

        Vector3 start = pizza.transform.position;
        Quaternion startRotation = pizza.transform.rotation;
        Transform end = outputStack.StackOrigin;
        float timer = 0f;
        float duration = Mathf.Max(0.01f, transferDuration);

        while (timer < duration && pizza != null)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            pizza.transform.position = Vector3.Lerp(start, end.position, t);
            pizza.transform.rotation = Quaternion.Slerp(startRotation, end.rotation, t);
            yield return null;
        }
    }
}
