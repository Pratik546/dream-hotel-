using UnityEngine;
using UnityEngine.SceneManagement;
using System;

/// <summary>
/// Persistent singleton that survives scene reloads.
/// Tracks and saves Kills, Deaths, Coins, TimePlayed, AppleCount.
/// Place on a GameObject named "AdvancedGameManager" in your first loaded scene.
/// </summary>
public class AdvancedGameManager : MonoBehaviour
{
    public static AdvancedGameManager Instance { get; private set; }

    // ── Persistent stats ──────────────────────────────────────────────────────
    public int Kills      { get; private set; }
    public int Deaths     { get; private set; }
    public int Coins      { get; private set; }
    public float TimePlayed { get; private set; }
    public int AppleCount { get; private set; }

    // ── PlayerPrefs keys ──────────────────────────────────────────────────────
    private const string KEY_KILLS   = "Stats_Kills";
    private const string KEY_DEATHS  = "Stats_Deaths";
    private const string KEY_COINS   = "Stats_Coins";
    private const string KEY_TIME    = "Stats_TimePlayed";
    private const string KEY_APPLES  = "Stats_AppleCount";

    // ── Events ────────────────────────────────────────────────────────────────
    /// <summary>Fired whenever any stat changes. UI subscribes to this.</summary>
    public static event Action OnStatsChanged;

    // ── Auto-save interval ────────────────────────────────────────────────────
    private const float SAVE_INTERVAL = 30f;
    private float _saveTimer;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Prevent duplicate when scene reloads
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadStats();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Update()
    {
        // Accumulate unscaled time so pause doesn't break the timer
        TimePlayed += Time.unscaledDeltaTime;

        _saveTimer += Time.unscaledDeltaTime;
        if (_saveTimer >= SAVE_INTERVAL)
        {
            _saveTimer = 0f;
            SaveStats();
        }
    }

    private void OnApplicationQuit()
    {
        SaveStats();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Scene events
    // ─────────────────────────────────────────────────────────────────────────

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Let all scene objects initialise first, then broadcast stats
        OnStatsChanged?.Invoke();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Stat mutators
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Call from enemy-death logic.</summary>
    public void RegisterKill()
    {
        Kills++;
        SaveStats();
        OnStatsChanged?.Invoke();
        Debug.Log($"[AdvancedGameManager] Kill registered. Total: {Kills}");
    }

    /// <summary>Call once from PlayerHealth.Die(). Guarded there against double-calls.</summary>
    public void RegisterDeath()
    {
        Deaths++;
        SaveStats();
        OnStatsChanged?.Invoke();
        Debug.Log($"[AdvancedGameManager] Death registered. Total: {Deaths}");
    }

    /// <summary>Add coin/currency to the persistent lifetime total.</summary>
    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        Coins += amount;
        SaveStats();
        OnStatsChanged?.Invoke();
    }

    /// <summary>Increment apple counter.</summary>
    public void AddApple()
    {
        AppleCount++;
        SaveStats();
        OnStatsChanged?.Invoke();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Restart
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Fully reloads the active scene. Stats survive because AdvancedGameManager
    /// is DontDestroyOnLoad. Time.timeScale is restored before loading.
    /// </summary>
    public void RestartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Save / Load
    // ─────────────────────────────────────────────────────────────────────────

    public void SaveStats()
    {
        PlayerPrefs.SetInt(KEY_KILLS,   Kills);
        PlayerPrefs.SetInt(KEY_DEATHS,  Deaths);
        PlayerPrefs.SetInt(KEY_COINS,   Coins);
        PlayerPrefs.SetFloat(KEY_TIME,  TimePlayed);
        PlayerPrefs.SetInt(KEY_APPLES,  AppleCount);
        PlayerPrefs.Save();
    }

    public void LoadStats()
    {
        Kills      = PlayerPrefs.GetInt(KEY_KILLS,    0);
        Deaths     = PlayerPrefs.GetInt(KEY_DEATHS,   0);
        Coins      = PlayerPrefs.GetInt(KEY_COINS,    0);
        TimePlayed = PlayerPrefs.GetFloat(KEY_TIME,   0f);
        AppleCount = PlayerPrefs.GetInt(KEY_APPLES,   0);
        Debug.Log($"[AdvancedGameManager] Stats loaded — K:{Kills} D:{Deaths} C:{Coins} T:{TimePlayed:F0}s A:{AppleCount}");
    }
}
