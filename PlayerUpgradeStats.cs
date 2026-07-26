using UnityEngine;
using DreamHotel.UnlockSystem;

public class PlayerUpgradeStats : MonoBehaviour
{
    private const int StatCount = 6;

    [Header("Player Upgrade Stats")]
    public float moveSpeed = 5f;
    public int carryCapacity = 2;
    public float serveSpeed = 1f;
    public float cleaningSpeed = 1f;
    public float profitMultiplier = 1f;
    public float moneyMagnet = 1f;

    [Header("Upgrade Scaling")]
    public float moveSpeedIncrement = 1.5f;
    public int carryCapacityIncrement = 1;
    public float serveSpeedIncrement = 0.2f;
    public float cleaningSpeedIncrement = 0.2f;
    public float profitIncrement = 0.1f;
    public float moneyMagnetIncrement = 0.1f;

    [Header("Progression Limits")]
    public int maxLevel = 10;

    // Per-stat level, independent per index (0=MoveSpeed,1=CarryCapacity,2=Profit,3=ServeSpeed,4=CleaningSpeed,5=MoneyMagnet).
    private readonly int[] levels = new int[StatCount];

    // Inspector-authored starting values, captured before any saved level is reapplied.
    private float _baseMoveSpeed, _baseServeSpeed, _baseCleaningSpeed, _baseProfitMultiplier, _baseMoneyMagnet;
    private int _baseCarryCapacity;

    private void Awake()
    {
        _baseMoveSpeed = moveSpeed;
        _baseCarryCapacity = carryCapacity;
        _baseServeSpeed = serveSpeed;
        _baseCleaningSpeed = cleaningSpeed;
        _baseProfitMultiplier = profitMultiplier;
        _baseMoneyMagnet = moneyMagnet;

        for (int i = 0; i < StatCount; i++)
            levels[i] = Mathf.Clamp(SaveManager.LoadPlayerStatLevel(i, 1), 1, maxLevel);

        ApplyStatFromLevel(0);
        ApplyStatFromLevel(1);
        ApplyStatFromLevel(2);
        ApplyStatFromLevel(3);
        ApplyStatFromLevel(4);
        ApplyStatFromLevel(5);
    }

    private void ApplyStatFromLevel(int index)
    {
        int steps = levels[index] - 1;
        switch (index)
        {
            case 0: moveSpeed = _baseMoveSpeed + steps * moveSpeedIncrement; break;
            case 1: carryCapacity = _baseCarryCapacity + steps * carryCapacityIncrement; break;
            case 2: profitMultiplier = _baseProfitMultiplier + steps * profitIncrement; break;
            case 3: serveSpeed = _baseServeSpeed + steps * serveSpeedIncrement; break;
            case 4: cleaningSpeed = _baseCleaningSpeed + steps * cleaningSpeedIncrement; break;
            case 5: moneyMagnet = _baseMoneyMagnet + steps * moneyMagnetIncrement; break;
        }
    }

    public int GetLevel(int index)
    {
        if (index < 0 || index >= StatCount) return 1;
        return Mathf.Clamp(levels[index], 1, maxLevel);
    }

    public float GetProgress(int index)
    {
        return Mathf.Clamp01((float)GetLevel(index) / maxLevel);
    }

    public int GetUpgradeCost(int index)
    {
        return 50 + (GetLevel(index) - 1) * 25;
    }

    public bool IsMaxLevel(int index)
    {
        return GetLevel(index) >= maxLevel;
    }

    private bool TryLevelUp(int index)
    {
        if (IsMaxLevel(index)) return false;
        levels[index] = Mathf.Min(maxLevel, GetLevel(index) + 1);
        SaveManager.SavePlayerStatLevel(index, levels[index]);
        return true;
    }

    public bool UpgradeMoveSpeed()
    {
        if (!TryLevelUp(0)) return false;
        moveSpeed += moveSpeedIncrement;
        return true;
    }

    public bool UpgradeCarryCapacity()
    {
        if (!TryLevelUp(1)) return false;
        carryCapacity += carryCapacityIncrement;
        return true;
    }

    public bool UpgradeProfit()
    {
        if (!TryLevelUp(2)) return false;
        profitMultiplier += profitIncrement;
        return true;
    }

    public bool UpgradeServeSpeed()
    {
        if (!TryLevelUp(3)) return false;
        serveSpeed += serveSpeedIncrement;
        return true;
    }

    public bool UpgradeCleaningSpeed()
    {
        if (!TryLevelUp(4)) return false;
        cleaningSpeed += cleaningSpeedIncrement;
        return true;
    }

    public bool UpgradeMoneyMagnet()
    {
        if (!TryLevelUp(5)) return false;
        moneyMagnet += moneyMagnetIncrement;
        return true;
    }

    public void ApplyReward()
    {
        moveSpeed += 1f;
        serveSpeed += 0.25f;
        profitMultiplier += 0.1f;
    }
}
