using UnityEngine;

public class PlayerPizzaStack : MonoBehaviour
{
    // Player root must have this script. Assign handStack to the player's carry PizzaStackPoint.
    public PizzaStackPoint handStack;
    public int maxCarry = 2;
    public PlayerController playerController;
    public bool debugLogs;
    private PlayerUpgradeStats upgradeStats;

    private Animator animator;

    public int Count => handStack != null ? handStack.Count : 0;
    public Transform HandStackOrigin => handStack != null ? handStack.transform : transform;

    private void Awake()
    {
        if (playerController == null)
            playerController = GetComponentInParent<PlayerController>();

        if (playerController == null)
            playerController = transform.root.GetComponent<PlayerController>();

        animator = playerController != null && playerController.animator != null
            ? playerController.animator
            : GetComponentInChildren<Animator>();

        if (playerController != null)
            upgradeStats = playerController.upgradeStats;

        if (upgradeStats == null)
            upgradeStats = FindFirstObjectByType<PlayerUpgradeStats>();

        if (handStack == null)
            handStack = GetComponentInChildren<PizzaStackPoint>();

        if (handStack == null)
        {
            GameObject stackObject = new GameObject("RightHandPizzaPoint");
            stackObject.transform.SetParent(transform, false);
            stackObject.transform.localPosition = new Vector3(0.35f, 1.25f, 0.35f);
            handStack = stackObject.AddComponent<PizzaStackPoint>();
            handStack.enableBob = false;
        }

        UpdateCarryState();

        // Ensure the player starts with the baseline number of pizzas (2) if empty.
        RefreshCapacityFromUpgrades();
        int desiredStart = Mathf.Max(2, maxCarry);
        if (Count == 0)
        {
            int toAdd = Mathf.Min(desiredStart, maxCarry);
            for (int i = 0; i < toAdd; i++)
                handStack.AddPizza(null);
            UpdateCarryState();
        }
    }

    public bool CanAddPizza()
    {
        RefreshCapacityFromUpgrades();
        bool canAdd = handStack != null && Count < maxCarry;
        if (debugLogs && !canAdd)
        {
            string reason = handStack == null ? "handStack missing" : $"carry full {Count}/{maxCarry}";
            Debug.Log($"[{name}] Cannot add pizza: {reason}", this);
        }

        return canAdd;
    }

    public bool HasPizza()
    {
        return handStack != null && handStack.HasPizza();
    }

    public void AddPizza()
    {
        AddPizza(null);
    }

    public void AddPizza(GameObject pizzaPrefab)
    {
        if (!CanAddPizza())
            return;

        handStack.AddPizza(pizzaPrefab);
        UpdateCarryState();
        Debug.Log($"[PlayerPizzaStack] Pizza added. Count = {Count}, IsCarrying = {HasPizza().ToString().ToLowerInvariant()}", this);
    }

    public void AddExistingPizza(GameObject pizza)
    {
        if (pizza == null || !CanAddPizza())
            return;

        handStack.AddExistingPizza(pizza);
        UpdateCarryState();
        Debug.Log($"[PlayerPizzaStack] Existing pizza added. Count = {Count}, IsCarrying = {HasPizza().ToString().ToLowerInvariant()}", this);
    }

    public GameObject RemovePizza()
    {
        return RemovePizza(out _);
    }

    public GameObject RemovePizza(out GameObject removedPizzaPrefab)
    {
        if (!HasPizza())
        {
            removedPizzaPrefab = null;
            return null;
        }

        GameObject pizza = handStack.RemovePizzaAndReturn(out removedPizzaPrefab);
        UpdateCarryState();
        Debug.Log("[PlayerPizzaStack] Removed pizza. Count = " + Count, this);

        return pizza;
    }

    private void UpdateCarryState()
    {
        RefreshCapacityFromUpgrades();
        bool carrying = Count > 0;

        if (playerController != null)
            playerController.isCarrying = carrying;

        if (animator == null && playerController != null)
            animator = playerController.animator;

        if (animator != null)
            animator.SetBool("IsCarrying", carrying);

        Debug.Log("[PlayerPizzaStack] Carry state updated: " + carrying + " Count: " + Count, this);
    }

    private void RefreshCapacityFromUpgrades()
    {
        if (upgradeStats != null)
        {
            maxCarry = Mathf.Max(2, upgradeStats.carryCapacity);
        }
        else
        {
            maxCarry = Mathf.Max(2, maxCarry);
        }
    }
}
