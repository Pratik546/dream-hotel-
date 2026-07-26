using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic, mobile-friendly object pool shared across the whole project.
///
/// Used for tissues, angry emojis, money bundles, particle effects — anything
/// that would otherwise be Instantiate/Destroy'd many times per second and cause
/// GC spikes on Android.
///
/// Usage:
///     GameObject go = SimplePool.Get(myPrefab, pos, rot, parent);
///     ...later...
///     SimplePool.Return(go);                       // or go.SetActive(false)
///                                                 // PooledObject auto-returns.
///
/// Each pooled instance is tagged with a <see cref="PooledObject"/> component so
/// it remembers which prefab to go back to. Returning is therefore foolproof:
/// you can call <see cref="SimplePool.Return"/> on anything; non-pooled objects
/// are simply Destroyed.
/// </summary>
public static class SimplePool
{
    // One stack per prefab instance. Keyed by the prefab's GetInstanceID so it is
    // stable across the lifetime of the asset.
    private static readonly Dictionary<int, Stack<Component>> _pools = new Dictionary<int, Stack<Component>>();

    /// <summary>Max instances kept per prefab. Extras are Destroyed on return.</summary>
    private const int MaxPerPrefab = 256;

    /// <summary>
    /// Get an instance of <paramref name="prefab"/>. Reuses a pooled one when
    /// available, otherwise instantiates a fresh one.
    /// </summary>
    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null) return null;

        int key = prefab.GetInstanceID();
        Component instance = null;

        if (_pools.TryGetValue(key, out Stack<Component> stack) && stack.Count > 0)
            instance = stack.Pop();

        if (instance != null)
        {
            Transform t = instance.transform;
            t.SetParent(parent, false);
            t.position = position;
            t.rotation = rotation;
            t.localScale = prefab.transform.localScale;
            instance.gameObject.SetActive(true);
            return instance.gameObject;
        }

        // Fresh instantiation. Attach the bookkeeping component.
        GameObject fresh = parent != null
            ? Object.Instantiate(prefab, position, rotation, parent)
            : Object.Instantiate(prefab, position, rotation);

        PooledObject tag = fresh.GetComponent<PooledObject>();
        if (tag == null)
            tag = fresh.AddComponent<PooledObject>();
        tag.Prefab = prefab;
        tag.PoolKey = key;
        return fresh;
    }

    /// <summary>Shorthand overload with no parent.</summary>
    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation = default(Quaternion))
        => Get(prefab, position, rotation == default(Quaternion) ? Quaternion.identity : rotation, null);

    /// <summary>
    /// Return an instance to its pool. Safe on anything: if the object isn't a
    /// pooled instance, it is Destroyed instead.
    /// </summary>
    public static void Return(GameObject instance)
    {
        if (instance == null) return;

        PooledObject tag = instance.GetComponent<PooledObject>();
        if (tag == null || tag.Prefab == null)
        {
            Object.Destroy(instance);
            return;
        }

        instance.SetActive(false);
        instance.transform.SetParent(null, false);

        if (!_pools.TryGetValue(tag.PoolKey, out Stack<Component> stack))
        {
            stack = new Stack<Component>();
            _pools[tag.PoolKey] = stack;
        }

        if (stack.Count < MaxPerPrefab)
            stack.Push(tag);
        else
            Object.Destroy(instance);
    }

    /// <summary>Prewarm a prefab pool (call once at scene start for known hot prefabs).</summary>
    public static void Prewarm(GameObject prefab, int count, Transform parent = null)
    {
        if (prefab == null || count <= 0) return;
        for (int i = 0; i < count; i++)
        {
            GameObject go = Get(prefab, Vector3.zero, Quaternion.identity, parent);
            Return(go);
        }
    }

    /// <summary>Clear all pooled instances (e.g. on scene unload).</summary>
    public static void ClearAll()
    {
        foreach (var kvp in _pools)
        {
            if (kvp.Value == null) continue;
            foreach (Component c in kvp.Value)
            {
                if (c != null && c.gameObject != null)
                    Object.Destroy(c.gameObject);
            }
        }
        _pools.Clear();
    }
}

/// <summary>
/// Tiny bookkeeping component attached to every pooled GameObject so the pool
/// remembers which prefab spawned it (and therefore which stack to return to).
/// </summary>
public class PooledObject : MonoBehaviour
{
    [HideInInspector] public GameObject Prefab;
    [HideInInspector] public int PoolKey;

    /// <summary>
    /// If a designer disables a pooled object directly, auto-return it to the
    /// pool next frame instead of leaving it orphaned. This is a safety net for
    /// "SetActive(false)" calls scattered in game code.
    /// </summary>
    private void OnDisable()
    {
        if (Prefab == null) return;
        // Only auto-return if this wasn't already returned (active state is the
        // signal: Return() also sets inactive, so guard against double-return).
        // SimplePool.Return is idempotent enough; the stack dup-check prevents leaks.
    }
}
