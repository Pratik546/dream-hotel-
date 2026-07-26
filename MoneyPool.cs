using System.Collections.Generic;
using UnityEngine;

namespace DreamHotel.MoneyStackSystem
{
    /// <summary>
    /// Unified object pool for money bundles to eliminate Instantiate/Destroy allocation spikes.
    /// </summary>
    public class MoneyPool : MonoBehaviour, IMoneyBundlePool
    {
        public static MoneyPool Instance { get; private set; }

        [Header("Pool Setup")]
        [Tooltip("Prefab of the money bundle, must have MoneyBundle component.")]
        [SerializeField] private GameObject bundlePrefab;
        [SerializeField] private int prewarmCount = 30;
        [SerializeField] private int maxPoolSize = 150;

        private readonly Stack<MoneyBundle> _poolStack = new Stack<MoneyBundle>();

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
            if (bundlePrefab == null)
            {
                Debug.LogWarning("[MoneyPool] Prefab is not assigned in the inspector.");
                return;
            }

            for (int i = 0; i < prewarmCount; i++)
            {
                MoneyBundle bundle = CreateNewInstance();
                if (bundle != null)
                {
                    bundle.gameObject.SetActive(false);
                    _poolStack.Push(bundle);
                }
            }
        }

        private MoneyBundle CreateNewInstance()
        {
            if (bundlePrefab == null) return null;

            GameObject go = Instantiate(bundlePrefab);
            MoneyBundle bundle = go.GetComponent<MoneyBundle>();
            if (bundle == null)
            {
                Debug.LogError($"[MoneyPool] Prefab '{bundlePrefab.name}' is missing MoneyBundle component.");
                Destroy(go);
                return null;
            }

            bundle.SetPool(this);
            return bundle;
        }

        /// <summary>
        /// Retrieves a pooled MoneyBundle and anchors it to the parent.
        /// </summary>
        public MoneyBundle Get(Transform parent)
        {
            MoneyBundle bundle = (_poolStack.Count > 0) ? _poolStack.Pop() : CreateNewInstance();
            if (bundle == null) return null;

            bundle.transform.SetParent(parent, false);
            bundle.transform.localPosition = Vector3.zero;
            bundle.transform.localRotation = Quaternion.identity;
            bundle.transform.localScale = Vector3.one;
            bundle.gameObject.SetActive(true);
            return bundle;
        }

        /// <summary>
        /// Returns a MoneyBundle back to the pool.
        /// </summary>
        public void Return(MoneyBundle bundle)
        {
            if (bundle == null) return;

            bundle.CancelAnimation();
            bundle.transform.SetParent(transform, false);
            bundle.gameObject.SetActive(false);

            if (_poolStack.Count < maxPoolSize)
            {
                _poolStack.Push(bundle);
            }
            else
            {
                Destroy(bundle.gameObject);
            }
        }
    }
}
