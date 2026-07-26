using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DreamHotel.MoneyStackSystem;

[RequireComponent(typeof(Collider))]
public class MoneyStack : MonoBehaviour
{
    [Header("Stack Configurations")]
    [SerializeField] private GameObject moneyBundlePrefab;
    [SerializeField] private Transform stackPoint;
    [SerializeField] private int moneyPerBundle = 10;
    [SerializeField] private int maxVisibleBundles = 30;

    [Header("3D Grid Layout")]
    [SerializeField] private int columns = 2; // Width (X axis)
    [SerializeField] private int rows = 3;    // Depth (Z axis)
    [SerializeField] private float spacingX = 0.25f;
    [SerializeField] private float spacingY = 0.05f;
    [SerializeField] private float spacingZ = 0.4f;

    [Header("Audio & Visuals")]
    [SerializeField] private AudioClip collectSound;
    [SerializeField] private ParticleSystem collectParticle;
    [SerializeField] private AudioSource audioSource;

    [Header("Collection Trigger")]
    [Tooltip("Dedicated trigger volume the player walks into to collect this stack. Leave empty to auto-create a child trigger, so the GameObject's own Collider (e.g. the Counter's solid BoxCollider) is never modified.")]
    [SerializeField] private Collider collectionTrigger;

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    private readonly List<MoneyBundle> visibleBundles = new List<MoneyBundle>();
    private int storedMoney;
    private int flyingToStackCount;

    public int MoneyPerBundle => moneyPerBundle;
    public int CurrentMoney => storedMoney;
    public int BundleCount => visibleBundles.Count;

    // Safe accessor — stackPoint always valid after this call
    private Transform StackPoint
    {
        get
        {
            if (stackPoint == null) stackPoint = transform;
            return stackPoint;
        }
    }

    private void Awake()
    {
        // Force initialization before anything else can call us
        _ = StackPoint;

        EnsureCollectionTrigger();

        if (moneyBundlePrefab == null && MoneyPool.Instance == null && MoneyStackPool.Instance == null)
            Debug.LogWarning("[MoneyStack] No moneyBundlePrefab assigned and no pool found in the scene - money bundles will not spawn.", this);
    }

    // Never touches GetComponent<Collider>() on this GameObject - on the live Counter, that
    // collider is the physical BoxCollider used for solid collision, and forcing it into a
    // trigger here used to make the Counter walk-through-able the instant Play Mode started.
    private void EnsureCollectionTrigger()
    {
        if (collectionTrigger != null)
        {
            collectionTrigger.isTrigger = true;
            return;
        }

        GameObject triggerObject = new GameObject("MoneyStack_CollectionTrigger");
        triggerObject.transform.SetParent(transform, false);
        triggerObject.transform.localPosition = Vector3.zero;

        BoxCollider box = triggerObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(columns * spacingX + 0.5f, 1f, rows * spacingZ + 0.5f);
        collectionTrigger = box;

        if (debugLogs)
            Debug.Log("[MoneyStack] No collectionTrigger assigned - auto-created a child trigger collider.", this);
    }

    // ─────────────────────────────────────────────────────────────────
    //  PUBLIC API
    // ─────────────────────────────────────────────────────────────────

    /// <summary>Instantly adds money (used as fallback or for legacy systems).</summary>
    public void AddMoney(int amount)
    {
        if (amount <= 0) return;

        storedMoney += amount;
        RefreshVisibleStack();

        if (debugLogs)
            Debug.Log($"[MoneyStack] Instantly added ${amount}. Total stored: ${storedMoney}. Visible: {visibleBundles.Count}", this);
    }

    /// <summary>Spawns a bundle that flies from startPos to the stack.</summary>
    public void AddMoneyWithFly(int amount, Vector3 startPos)
    {
        if (amount <= 0) return;

        // If stack is visually full, just add the money value directly
        int currentTotalPotentialBundles = visibleBundles.Count + flyingToStackCount;
        if (currentTotalPotentialBundles >= maxVisibleBundles)
        {
            storedMoney += amount;
            if (debugLogs)
                Debug.Log($"[MoneyStack] Stack full. Added ${amount} directly. Stored: ${storedMoney}", this);
            return;
        }

        // Calculate target slot
        int targetSlot = currentTotalPotentialBundles;
        Vector3 localTargetPos = CalculateGridPosition(targetSlot);
        Vector3 worldTargetPos = StackPoint.TransformPoint(localTargetPos);

        // Get a bundle from the pool
        MoneyBundle bundle = GetBundleFromPool();
        if (bundle == null)
        {
            storedMoney += amount;
            return;
        }

        flyingToStackCount++;

        if (debugLogs || DebugConfig.Enabled)
            Debug.Log($"[MoneyStack] Money Spawned: ${amount} bundle flying to stack.", this);

        // Fly the bundle to the stack using DOTween
        MoneyFlyAnimation.Fly(bundle.transform, startPos, worldTargetPos, 0.45f, 1.5f, () =>
        {
            flyingToStackCount = Mathf.Max(0, flyingToStackCount - 1);
            storedMoney += amount;

            // Make sure we don't exceed max visibility on arrival
            if (visibleBundles.Count < maxVisibleBundles)
            {
                bundle.transform.SetParent(StackPoint, false);
                bundle.transform.localRotation = Quaternion.identity;
                bundle.SetBaseLocalPos(localTargetPos);
                bundle.Spawn(); // plays idle spin/bob
                visibleBundles.Add(bundle);
            }
            else
            {
                // Pool overflow safety
                ReturnBundle(bundle);
            }

            if (debugLogs || DebugConfig.Enabled)
                Debug.Log($"[MoneyStack] Money Added To Stack. Stored: ${storedMoney}. Visible: {visibleBundles.Count}", this);
        });
    }

    /// <summary>Pops a value from the stack's total balance. Returns true if money was available.</summary>
    public bool PopMoney(out int amount)
    {
        if (storedMoney <= 0)
        {
            amount = 0;
            return false;
        }

        amount = Mathf.Min(moneyPerBundle, storedMoney);
        storedMoney -= amount;
        return true;
    }

    /// <summary>Pops the top physical bundle off the stack.</summary>
    public MoneyBundle PopBundle()
    {
        if (visibleBundles.Count == 0) return null;

        int lastIndex = visibleBundles.Count - 1;
        MoneyBundle bundle = visibleBundles[lastIndex];
        visibleBundles.RemoveAt(lastIndex);

        // Stop the idle bob/spin before handing this off - otherwise it keeps writing
        // localPosition every frame and fights whatever flies the bundle next (jitter).
        bundle.CancelAnimation();

        // Replenish the stack from stored money if we have unrepresented cash
        ReplenishVisibleStack();

        return bundle;
    }

    /// <summary>Plays collection effects.</summary>
    public void PlayCollectEffects()
    {
        if (collectParticle != null)
            collectParticle.Play();

        if (audioSource != null && collectSound != null)
            audioSource.PlayOneShot(collectSound);
    }

    // ─────────────────────────────────────────────────────────────────
    //  INTERNAL
    // ─────────────────────────────────────────────────────────────────

    private void RefreshVisibleStack()
    {
        int targetVisible = Mathf.Min(storedMoney / moneyPerBundle, maxVisibleBundles);

        // Remove excess
        while (visibleBundles.Count > targetVisible)
        {
            int lastIndex = visibleBundles.Count - 1;
            ReturnBundle(visibleBundles[lastIndex]);
            visibleBundles.RemoveAt(lastIndex);
        }

        // Spawn missing
        while (visibleBundles.Count < targetVisible)
        {
            SpawnBundleAtSlot(visibleBundles.Count);
        }
    }

    private void ReplenishVisibleStack()
    {
        int targetVisible = Mathf.Min(storedMoney / moneyPerBundle, maxVisibleBundles);
        while (visibleBundles.Count < targetVisible)
        {
            SpawnBundleAtSlot(visibleBundles.Count);
        }
    }

    private void SpawnBundleAtSlot(int slotIndex)
    {
        MoneyBundle bundle = GetBundleFromPool();
        if (bundle == null) return;

        Vector3 localPos = CalculateGridPosition(slotIndex);
        bundle.transform.SetParent(StackPoint, false);
        bundle.transform.localRotation = Quaternion.identity;
        bundle.SetBaseLocalPos(localPos);
        bundle.Spawn();

        visibleBundles.Add(bundle);
    }

    private Vector3 CalculateGridPosition(int index)
    {
        int bundlesPerLayer = columns * rows;
        int layer = index / bundlesPerLayer;
        int indexInLayer = index % bundlesPerLayer;
        int col = indexInLayer % columns;
        int row = indexInLayer / columns;

        // Center the stack around stackPoint
        float offsetX = -(columns - 1) * spacingX * 0.5f;
        float offsetZ = -(rows - 1) * spacingZ * 0.5f;

        return new Vector3(
            offsetX + col * spacingX,
            layer * spacingY,
            offsetZ + row * spacingZ
        );
    }

    private MoneyBundle GetBundleFromPool()
    {
        if (MoneyPool.Instance != null)
            return MoneyPool.Instance.Get(StackPoint);

        if (MoneyStackPool.Instance != null && MoneyStackPool.Instance.HasValidPrefab)
            return MoneyStackPool.Instance.Get(StackPoint);

        if (moneyBundlePrefab != null)
        {
            GameObject go = Instantiate(moneyBundlePrefab);
            MoneyBundle b = go.GetComponent<MoneyBundle>();
            if (b != null) return b;
            Destroy(go);
        }

        return null;
    }

    private void ReturnBundle(MoneyBundle bundle)
    {
        if (bundle == null) return;

        if (MoneyPool.Instance != null)
            MoneyPool.Instance.Return(bundle);
        else if (MoneyStackPool.Instance != null && MoneyStackPool.Instance.HasValidPrefab)
            MoneyStackPool.Instance.Return(bundle);
        else
            Destroy(bundle.gameObject);
    }

    public void Clear()
    {
        for (int i = visibleBundles.Count - 1; i >= 0; i--)
        {
            ReturnBundle(visibleBundles[i]);
        }
        visibleBundles.Clear();
        storedMoney = 0;
        flyingToStackCount = 0;
    }

    private void OnDisable()
    {
        Clear();
    }
}
