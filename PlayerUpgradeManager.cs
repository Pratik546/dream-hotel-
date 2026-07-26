using UnityEngine;
using System;
using DreamHotel.UnlockSystem;

/// <summary>
/// Manages player upgrades: speed, capacity, profit
/// Persists upgrades to SaveManager
/// </summary>
public class PlayerUpgradeManager : MonoBehaviour
{
    [Header("Upgrade Settings")]
    [SerializeField] private int maxCapacity = 8;
    [SerializeField] private int startCapacity = 2;
    [SerializeField] private float baseSpeed = 5f;
    [SerializeField] private float maxSpeed = 8f;
    [SerializeField] private float profitMultiplierStart = 1f;
    [SerializeField] private float maxProfitMultiplier = 2f;

    [Header("Upgrade Costs (increases per level)")]
    [SerializeField] private int baseCapacityCost = 100;
    [SerializeField] private int baseSpeedCost = 150;
    [SerializeField] private int baseProfitCost = 200;

    [Header("Gameplay References")]
    [SerializeField] private PlayerUpgradeStats upgradeStats;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    // Current upgrade levels (0 = no upgrades)
    private int _capacityLevel = 0;
    private int _speedLevel = 0;
    private int _profitLevel = 0;

    // Events for UI updates
    public event Action<int, int> OnCapacityUpgraded;  // (newCapacity, cost)
    public event Action<float, int> OnSpeedUpgraded;   // (newSpeed, cost)
    public event Action<float, int> OnProfitUpgraded;  // (newMultiplier, cost)
    public event Action<int> OnUpgradeButtonPressed;   // (upgradeType: 0=capacity, 1=speed, 2=profit)

    public static PlayerUpgradeManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (upgradeStats == null)
            upgradeStats = FindFirstObjectByType<PlayerUpgradeStats>();
        LoadUpgrades();
    }

    /// <summary>
    /// Get current pizza capacity
    /// </summary>
    public int GetCurrentCapacity()
    {
        if (upgradeStats != null)
            return Mathf.Min(Mathf.Max(2, upgradeStats.carryCapacity), maxCapacity);

        int capacity = startCapacity + (_capacityLevel * 1); // +1 per level
        return Mathf.Min(capacity, maxCapacity);
    }

    /// <summary>
    /// Get current player speed
    /// </summary>
    public float GetCurrentSpeed()
    {
        if (upgradeStats != null)
            return Mathf.Min(upgradeStats.moveSpeed, maxSpeed);

        float speedIncrease = (_speedLevel * 0.5f); // +0.5 per level
        return Mathf.Min(baseSpeed + speedIncrease, maxSpeed);
    }

    /// <summary>
    /// Get current profit multiplier
    /// </summary>
    public float GetCurrentProfitMultiplier()
    {
        if (upgradeStats != null)
            return Mathf.Min(upgradeStats.profitMultiplier, maxProfitMultiplier);

        float multiplier = profitMultiplierStart + (_profitLevel * 0.1f); // +0.1 per level
        return Mathf.Min(multiplier, maxProfitMultiplier);
    }

    /// <summary>
    /// Try to upgrade capacity
    /// Returns true if successful
    /// </summary>
    public bool TryUpgradeCapacity()
    {
        if (GetCurrentCapacity() >= maxCapacity)
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Capacity already at max: " + maxCapacity);
            return false;
        }

        int cost = CalculateCapacityCost(_capacityLevel);

        if (!EconomyManager.Instance || !EconomyManager.Instance.CanSpend(cost))
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Insufficient funds for capacity upgrade. Need: " + cost);
            return false;
        }

        EconomyManager.Instance.SpendCash(cost);
        _capacityLevel++;
        if (upgradeStats != null)
            upgradeStats.UpgradeCarryCapacity();
        int newCapacity = GetCurrentCapacity();

        SaveManager.SavePlayerUpgrades(_capacityLevel, _speedLevel, _profitLevel);

        if (debugLogs)
            Debug.Log($"[PlayerUpgradeManager] Capacity upgraded to {newCapacity}. Cost: ${cost}. Level: {_capacityLevel}");

        OnCapacityUpgraded?.Invoke(newCapacity, cost);
        return true;
    }

    /// <summary>
    /// Try to upgrade speed
    /// Returns true if successful
    /// </summary>
    public bool TryUpgradeSpeed()
    {
        if (GetCurrentSpeed() >= maxSpeed)
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Speed already at max: " + maxSpeed);
            return false;
        }

        int cost = CalculateSpeedCost(_speedLevel);

        if (!EconomyManager.Instance || !EconomyManager.Instance.CanSpend(cost))
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Insufficient funds for speed upgrade. Need: " + cost);
            return false;
        }

        EconomyManager.Instance.SpendCash(cost);
        _speedLevel++;
        if (upgradeStats != null)
            upgradeStats.UpgradeMoveSpeed();
        float newSpeed = GetCurrentSpeed();

        SaveManager.SavePlayerUpgrades(_capacityLevel, _speedLevel, _profitLevel);

        if (debugLogs)
            Debug.Log($"[PlayerUpgradeManager] Speed upgraded to {newSpeed:F1}. Cost: ${cost}. Level: {_speedLevel}");

        OnSpeedUpgraded?.Invoke(newSpeed, cost);
        return true;
    }

    /// <summary>
    /// Try to upgrade profit
    /// Returns true if successful
    /// </summary>
    public bool TryUpgradeProfit()
    {
        if (GetCurrentProfitMultiplier() >= maxProfitMultiplier)
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Profit already at max: " + maxProfitMultiplier);
            return false;
        }

        int cost = CalculateProfitCost(_profitLevel);

        if (!EconomyManager.Instance || !EconomyManager.Instance.CanSpend(cost))
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Insufficient funds for profit upgrade. Need: " + cost);
            return false;
        }

        EconomyManager.Instance.SpendCash(cost);
        _profitLevel++;
        if (upgradeStats != null)
            upgradeStats.UpgradeProfit();
        float newMultiplier = GetCurrentProfitMultiplier();

        SaveManager.SavePlayerUpgrades(_capacityLevel, _speedLevel, _profitLevel);

        if (debugLogs)
            Debug.Log($"[PlayerUpgradeManager] Profit upgraded to {newMultiplier:F2}x. Cost: ${cost}. Level: {_profitLevel}");

        OnProfitUpgraded?.Invoke(newMultiplier, cost);
        return true;
    }

    /// <summary>
    /// Get cost for next capacity upgrade
    /// </summary>
    public int GetNextCapacityCost()
    {
        if (GetCurrentCapacity() >= maxCapacity)
            return 0;
        return CalculateCapacityCost(_capacityLevel);
    }

    /// <summary>
    /// Get cost for next speed upgrade
    /// </summary>
    public int GetNextSpeedCost()
    {
        if (GetCurrentSpeed() >= maxSpeed)
            return 0;
        return CalculateSpeedCost(_speedLevel);
    }

    /// <summary>
    /// Get cost for next profit upgrade
    /// </summary>
    public int GetNextProfitCost()
    {
        if (GetCurrentProfitMultiplier() >= maxProfitMultiplier)
            return 0;
        return CalculateProfitCost(_profitLevel);
    }

    /// <summary>
    /// Unlock a new employee
    /// </summary>
    public bool TryUnlockEmployee(int employeeIndex, int cost)
    {
        if (!EconomyManager.Instance || !EconomyManager.Instance.CanSpend(cost))
        {
            if (debugLogs)
                Debug.Log("[PlayerUpgradeManager] Insufficient funds to unlock employee. Need: " + cost);
            return false;
        }

        EconomyManager.Instance.SpendCash(cost);

        if (debugLogs)
            Debug.Log($"[PlayerUpgradeManager] Unlocked employee {employeeIndex}. Cost: ${cost}");

        // Notify EmployeeManager
        EmployeeManager manager = FindObjectOfType<EmployeeManager>();
        if (manager != null)
            manager.UnlockEmployee(employeeIndex);

        SaveManager.SaveEmployeeUnlocked(employeeIndex, true);
        return true;
    }

    // ===== PRIVATE HELPERS =====

    private int CalculateCapacityCost(int level)
    {
        return baseCapacityCost + (level * 50); // Increases by 50 each level
    }

    private int CalculateSpeedCost(int level)
    {
        return baseSpeedCost + (level * 75); // Increases by 75 each level
    }

    private int CalculateProfitCost(int level)
    {
        return baseProfitCost + (level * 100); // Increases by 100 each level
    }

    private void LoadUpgrades()
    {
        // LoadPlayerUpgrades(out capacityLevel, out speedLevel, out profitLevel)
        SaveManager.LoadPlayerUpgrades(out _capacityLevel, out _speedLevel, out _profitLevel);

        if (debugLogs)
            Debug.Log($"[PlayerUpgradeManager] Loaded upgrades - Capacity: {_capacityLevel}, Speed: {_speedLevel}, Profit: {_profitLevel}");
    }
}
