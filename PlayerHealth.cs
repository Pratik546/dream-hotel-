using UnityEngine;
using System;

/// <summary>
/// Attach to the Player GameObject alongside CharacterController.
/// Handles health, death, and ensures death is registered exactly once.
/// On scene reload the whole player is re-created fresh — no manual reset needed.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerHealth : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Health")]
    public int maxHealth = 100;

    [Header("Spawn")]
    [Tooltip("Leave (0,0,0) to stay at scene default position.")]
    public Vector3 spawnPosition;

    // ── Runtime ───────────────────────────────────────────────────────────────
    public int CurrentHealth { get; private set; }
    public bool IsDead       { get; private set; }

    // ── Events ────────────────────────────────────────────────────────────────
    /// <summary>Fired once when the player dies. GameOverUI subscribes to this.</summary>
    public static event Action OnPlayerDied;

    /// <summary>Fired whenever health changes (including death). HUD can subscribe.</summary>
    public static event Action<int, int> OnHealthChanged; // current, max

    // ── Component cache ───────────────────────────────────────────────────────
    private CharacterController _cc;
    private ThirdPersonController _tpc;   // EasyStart controller (may be null)
    private CameraController _camCtrl;    // EasyStart camera controller (may be null)
    private PlayerController _pc;         // Custom hotel controller (may be null)
    private Animator _animator;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        _cc       = GetComponent<CharacterController>();
        _tpc      = GetComponent<ThirdPersonController>();
        _pc       = GetComponent<PlayerController>();
        _animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        CurrentHealth = maxHealth;
        IsDead        = false;

        // Camera controller lives on a separate object — find it at Start
        _camCtrl = FindFirstObjectByType<CameraController>();

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        Debug.Log($"[PlayerHealth] Took {amount} damage. HP: {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Death
    // ─────────────────────────────────────────────────────────────────────────

    private void Die()
    {
        if (IsDead) return;   // guard: never fires twice
        IsDead = true;

        Debug.Log("[PlayerHealth] Player died.");

        // ── 1. Register death stat (exactly once) ─────────────────────────
        AdvancedGameManager.Instance?.RegisterDeath();

        // ── 2. Disable all movement so the player freezes ─────────────────
        if (_tpc  != null) _tpc.enabled  = false;
        if (_pc   != null) _pc.enabled   = false;
        if (_cc   != null) _cc.enabled   = false;
        if (_camCtrl != null) _camCtrl.enabled = false;

        // ── 3. Play death animation if available ──────────────────────────
        _animator?.SetTrigger("Die");

        // ── 4. Notify listeners (GameOverUI shows panel) ──────────────────
        OnPlayerDied?.Invoke();
    }
}
