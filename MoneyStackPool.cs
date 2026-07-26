using System.Collections.Generic;
using UnityEngine;

namespace DreamHotel.MoneyStackSystem
{
    /// <summary>
    /// Global, mobile-friendly object pool for money bundles.
    ///
    /// Every <see cref="MoneyStack"/> borrows bundles from here and returns them
    /// when collected. This avoids per-customer <c>Instantiate</c>/<c>Destroy</c>
    /// churn, which is the #1 mobile GC spike source in hyper-casual games.
    ///
    /// Put ONE of these anywhere in the scene (it survives scene loads).
    /// If no prefab is assigned, it logs a warning and lazily instantiates
    /// non-pooled bundles so the game still runs.
    /// </summary>
    public class MoneyStackPool : MonoBehaviour, IMoneyBundlePool
    {
        public static MoneyStackPool Instance { get; private set; }

        [Header("Pool Setup")]
        [Tooltip("Prefab of a single money bundle. Must have the MoneyBundle component.")]
        [SerializeField] private GameObject bundlePrefab;

        [Tooltip("How many bundles to pre-warm on awake.")]
        [SerializeField] private int prewarm = 24;

        [Tooltip("Max bundles kept in the pool. Extras are destroyed on return.")]
        [SerializeField] private int maxPoolSize = 200;

        // Reused free list. Not thread-safe (Unity main thread only) which is fine.
        private readonly Stack<MoneyBundle> _free = new Stack<MoneyBundle>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Prewarm();
        }

        private void Prewarm()
        {
            if (bundlePrefab == null) return;
            for (int i = 0; i < prewarm; i++)
            {
                MoneyBundle b = CreateFresh();
                if (b != null)
                {
                    b.gameObject.SetActive(false);
                    _free.Push(b);
                }
            }
        }

        /// <summary>Get a bundle, parented under the stack's anchor.</summary>
        public MoneyBundle Get(Transform parent)
        {
            MoneyBundle b = (_free.Count > 0) ? _free.Pop() : CreateFresh();
            if (b == null) return null;

            Transform t = b.transform;
            t.SetParent(parent, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            b.gameObject.SetActive(true);
            return b;
        }

        /// <summary>Return a bundle to the pool (or destroy if the pool is full).</summary>
        public void Return(MoneyBundle bundle)
        {
            if (bundle == null) return;

            bundle.CancelAnimation();
            bundle.transform.SetParent(transform, false);
            bundle.gameObject.SetActive(false);

            if (_free.Count < maxPoolSize)
                _free.Push(bundle);
            else
                Destroy(bundle.gameObject);
        }

        /// <summary>Make sure the prefab actually has a MoneyBundle on it.</summary>
        public bool HasValidPrefab => bundlePrefab != null;

        private MoneyBundle CreateFresh()
        {
            if (bundlePrefab == null)
            {
                Debug.LogWarning("[MoneyStackPool] No bundle prefab assigned. Assign one in the inspector.", this);
                return null;
            }

            GameObject go = Instantiate(bundlePrefab);
            MoneyBundle bundle = go.GetComponent<MoneyBundle>();
            if (bundle == null)
            {
                Debug.LogError($"[MoneyStackPool] Bundle prefab '{bundlePrefab.name}' is missing the MoneyBundle component.", this);
                Destroy(go);
                return null;
            }

            bundle.SetPool(this);
            return bundle;
        }

#if UNITY_EDITOR
        /// <summary>Editor-only: verify prefab on validate so designers catch mistakes early.</summary>
        private void OnValidate()
        {
            if (bundlePrefab != null && bundlePrefab.GetComponent<MoneyBundle>() == null)
                Debug.LogWarning($"[MoneyStackPool] '{bundlePrefab.name}' has no MoneyBundle component.", this);
        }
#endif
    }
}
