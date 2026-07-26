using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [Header("Economy")]
    public int startingCash = 100;
    public int currentCash;

    [Header("Debug")]
    public bool unlimitedMoney = false;
    public bool debugLogs = true;
    private int _preDebugCash = -1;

    [Header("UI")]
    public TextMeshProUGUI cashText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI settingsText;

    // Cash change event
    public event Action<int> OnCashChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        currentCash = startingCash;
        
        if (debugLogs)
            Debug.Log($"[EconomyManager] Initialized with ${startingCash}", this);
    }

    private void Update()
    {
        if (unlimitedMoney)
        {
            if (_preDebugCash == -1)
            {
                _preDebugCash = currentCash;
            }
            if (currentCash < 999999)
            {
                currentCash = 999999;
                UpdateUI();
            }
        }
        else
        {
            if (_preDebugCash != -1)
            {
                currentCash = _preDebugCash;
                _preDebugCash = -1;
                UpdateUI();
            }
        }
    }

    private void Start()
    {
        UpdateUI();
    }

    public void AddCash(int amount)
    {
        if (amount <= 0)
            return;

        int previousCash = currentCash;
        currentCash += amount;
        UpdateUI();
        OnCashChanged?.Invoke(currentCash);
        
        if (debugLogs)
            Debug.Log($"[EconomyManager] Added ${amount}. Balance: ${previousCash} → ${currentCash}", this);
    }

    public bool SpendCash(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (currentCash < amount)
        {
            if (debugLogs)
                Debug.LogWarning($"[EconomyManager] Cannot spend ${amount}. Balance: ${currentCash}", this);
            return false;
        }

        int previousCash = currentCash;
        currentCash -= amount;
        UpdateUI();
        OnCashChanged?.Invoke(currentCash);
        
        if (debugLogs)
            Debug.Log($"[EconomyManager] Spent ${amount}. Balance: ${previousCash} → ${currentCash}", this);
        return true;
    }

    public void SetCash(int amount)
    {
        int previousCash = currentCash;
        currentCash = amount;
        UpdateUI();
        OnCashChanged?.Invoke(currentCash);
        
        if (debugLogs)
            Debug.Log($"[EconomyManager] Cash set to ${amount} (was ${previousCash})", this);
    }

    /// <summary>
    /// Check if player can afford an amount
    /// </summary>
    public bool CanSpend(int amount)
    {
        return currentCash >= amount;
    }

    /// <summary>
    /// Get current cash amount
    /// </summary>
    public int GetCash()
    {
        return currentCash;
    }

    private void UpdateUI()
    {
        if (cashText != null)
            cashText.text = $" ${currentCash}";

        if (levelText != null)
            levelText.text = "Level: 1";

        if (settingsText != null)
            settingsText.text = "Settings";
    }
}
