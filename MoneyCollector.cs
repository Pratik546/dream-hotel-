using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DreamHotel.UnlockSystem;
using DreamHotel.MoneyStackSystem;

namespace DreamHotel.MoneyStackSystem
{
    /// <summary>
    /// Component attached to the player that detects nearby MoneyStacks and pulls bundles gradually.
    /// </summary>
    public class MoneyCollector : MonoBehaviour
    {
        [Header("Collection Settings")]
        [Tooltip("Interval in seconds between collecting money bundles.")]
        [SerializeField] private float collectInterval = 0.05f;

        [Tooltip("Time it takes for a bundle to fly to the player.")]
        [SerializeField] private float flyDuration = 0.25f;

        [Tooltip("Arc height of the flying bundle.")]
        [SerializeField] private float flyArcHeight = 1.0f;

        [Tooltip("Transform representing the player's hand/chest where money lands.")]
        [SerializeField] private Transform handReference;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private readonly List<MoneyStack> _activeStacks = new List<MoneyStack>();
        private PlayerUpgradeStats _upgradeStats;
        private float _baseCollectInterval;
        private float _baseFlyDuration;
        private Coroutine _collectRoutine;

        private void Awake()
        {
            _baseCollectInterval = collectInterval;
            _baseFlyDuration = flyDuration;

            if (handReference == null)
            {
                handReference = transform;
            }

            _upgradeStats = FindFirstObjectByType<PlayerUpgradeStats>();
            EnsureCollectionCollider();
        }

        private void OnTriggerEnter(Collider other)
        {
            MoneyStack stack = other.GetComponent<MoneyStack>();
            if (stack == null)
            {
                stack = other.GetComponentInParent<MoneyStack>();
            }

            if (stack != null && !_activeStacks.Contains(stack))
            {
                _activeStacks.Add(stack);
                StartCollectionLoop();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            MoneyStack stack = other.GetComponent<MoneyStack>();
            if (stack == null)
            {
                stack = other.GetComponentInParent<MoneyStack>();
            }

            if (stack != null && _activeStacks.Contains(stack))
            {
                _activeStacks.Remove(stack);
                if (_activeStacks.Count == 0)
                {
                    StopCollectionLoop();
                }
            }
        }

        private void StartCollectionLoop()
        {
            if (_collectRoutine == null)
            {
                _collectRoutine = StartCoroutine(CollectionLoopRoutine());
            }
        }

        private void StopCollectionLoop()
        {
            if (_collectRoutine != null)
            {
                StopCoroutine(_collectRoutine);
                _collectRoutine = null;
            }
        }

        private IEnumerator CollectionLoopRoutine()
        {
            WaitForSeconds wait = new WaitForSeconds(GetCurrentCollectInterval());

            while (_activeStacks.Count > 0)
            {
                // Clean up any destroyed stack references
                _activeStacks.RemoveAll(stack => stack == null || !stack.isActiveAndEnabled);

                if (_activeStacks.Count == 0) break;

                // Process first active stack
                MoneyStack activeStack = _activeStacks[0];
                int bundleValue;

                // Try to pop a value from the stack's balance
                if (activeStack.PopMoney(out bundleValue))
                {
                    // Pop the actual physical bundle to animate
                    MoneyBundle bundle = activeStack.PopBundle();
                    Vector3 startPos = bundle != null ? bundle.transform.position : activeStack.transform.position;

                    // Play audio/particle FX on collection start
                    activeStack.PlayCollectEffects();

                    // If we have a physical bundle, fly it
                    if (bundle != null)
                    {
                        Vector3 targetHandPos = handReference.position;
                        MoneyFlyAnimation.Fly(bundle.transform, startPos, targetHandPos, GetCurrentFlyDuration(), flyArcHeight, () =>
                        {
                            // Add value to economy ONLY after reaching the player
                            if (EconomyManager.Instance != null)
                            {
                                EconomyManager.Instance.AddCash(bundleValue);
                            }

                            if (debugLogs)
                                Debug.Log($"[MoneyCollector] Player Collected Money: ${bundleValue}", this);

                            // Show floating text at player's location
                            if (FloatingTextPool.Instance != null)
                            {
                                FloatingTextPool.Instance.ShowFloating(handReference.position + Vector3.up * 0.8f, $"+${bundleValue}", Color.green);
                            }

                            // Return the bundle to pool
                            if (MoneyPool.Instance != null)
                            {
                                MoneyPool.Instance.Return(bundle);
                            }
                            else if (MoneyStackPool.Instance != null)
                            {
                                MoneyStackPool.Instance.Return(bundle);
                            }
                        });
                    }
                    else
                    {
                        // Capped visual bundles fallback: add money directly
                        if (EconomyManager.Instance != null)
                        {
                            EconomyManager.Instance.AddCash(bundleValue);
                        }

                        if (debugLogs)
                            Debug.Log($"[MoneyCollector] Player Collected Money (fallback): ${bundleValue}", this);

                        if (FloatingTextPool.Instance != null)
                        {
                            FloatingTextPool.Instance.ShowFloating(handReference.position + Vector3.up * 0.8f, $"+${bundleValue}", Color.green);
                        }
                    }
                }
                else
                {
                    // If this stack is empty, remove it from active list
                    _activeStacks.RemoveAt(0);
                }

                yield return wait;
            }

            _collectRoutine = null;
        }

        private float GetCurrentCollectInterval()
        {
            if (_upgradeStats != null)
            {
                float speedMultiplier = Mathf.Max(0.5f, _upgradeStats.serveSpeed);
                return Mathf.Max(0.01f, _baseCollectInterval / speedMultiplier);
            }

            return _baseCollectInterval;
        }

        private float GetCurrentFlyDuration()
        {
            if (_upgradeStats != null)
            {
                return Mathf.Max(0.08f, _baseFlyDuration / Mathf.Max(0.5f, _upgradeStats.serveSpeed));
            }

            return _baseFlyDuration;
        }

        private void EnsureCollectionCollider()
        {
            Collider existingCollider = GetComponent<Collider>();
            if (existingCollider != null)
            {
                existingCollider.isTrigger = true;
                return;
            }

            SphereCollider trigger = gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.5f;

            if (_upgradeStats != null)
            {
                trigger.radius = Mathf.Max(1.5f, 1.5f * _upgradeStats.moneyMagnet);
            }
        }

        private void OnDisable()
        {
            StopCollectionLoop();
            _activeStacks.Clear();
        }
    }
}
