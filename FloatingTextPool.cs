using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace DreamHotel.UnlockSystem
{
    /// <summary>
    /// Mobile-friendly object pool for floating money / "UNLOCKED!" text.
    ///
    /// Singleton (lazy-created). If no <see cref="TMP_FontAsset"/> is assigned in
    /// the inspector, it auto-resolves the default TMP font at runtime so the
    /// system works out-of-the-box with zero setup.
    ///
    /// Usage:
    ///     FloatingTextPool.Instance.ShowFloating(worldPos, "$10", Color.green);
    /// </summary>
    public class FloatingTextPool : MonoBehaviour
    {
        public static FloatingTextPool Instance { get; private set; }

        [Header("Pool")]
        [Tooltip("How many floating-text items to pre-warm.")]
        [SerializeField] private int prewarm = 16;

        [Tooltip("Hard cap. Extra requests are ignored to protect framerate.")]
        [SerializeField] private int maxPoolSize = 64;

        [Header("Visual Defaults")]
        [Tooltip("Optional. If empty, the default TMP font is used.")]
        [SerializeField] private TMP_FontAsset font;

        [Tooltip("World units the text rises before fading out.")]
        [SerializeField] private float riseDistance = 1.2f;

        [Tooltip("Default lifetime in seconds.")]
        [SerializeField] private float defaultDuration = 0.8f;

        [Tooltip("Default text scale.")]
        [SerializeField] private float defaultScale = 0.25f;

        [Tooltip("Default font size.")]
        [SerializeField] private float defaultFontSize = 6f;

        private readonly Stack<FloatingText> _free = new Stack<FloatingText>();
        private readonly List<FloatingText> _active = new List<FloatingText>();
        private bool _initialised;

        // ─────────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // Persist between scenes so floating text keeps working everywhere.
            DontDestroyOnLoad(gameObject);
            Init();
        }

        private void Init()
        {
            if (_initialised) return;
            _initialised = true;

            if (font == null)
                font = TMP_Settings.defaultFontAsset;

            for (int i = 0; i < prewarm; i++)
                _free.Push(CreateItem());
        }

        // ─────────────────────────────────────────────────────────────────────
        //  PUBLIC API
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Spawn a floating text at a world position with sensible defaults.</summary>
        public void ShowFloating(Vector3 worldPos, string message, Color color)
            => ShowFloating(worldPos, message, color, defaultDuration, defaultScale);

        /// <summary>Spawn a floating text with full control over duration and scale.</summary>
        public void ShowFloating(Vector3 worldPos, string message, Color color, float duration, float scale)
        {
            if (!_initialised) Init();

            // Cap active items to protect framerate on low-end phones.
            if (_active.Count >= maxPoolSize) return;

            FloatingText item = Get();
            if (item == null) return;
            _active.Add(item);
            item.Play(worldPos, message, color, duration, scale, this);
        }

        /// <summary>Called by FloatingText when its animation finishes.</summary>
        public void Return(FloatingText item)
        {
            if (item == null) return;
            if (_active.Contains(item)) _active.Remove(item);
            if (_free.Count < maxPoolSize)
                _free.Push(item);
            else
                Destroy(item.gameObject); // safety valve
        }

        // ─────────────────────────────────────────────────────────────────────
        //  POOL MECHANICS
        // ─────────────────────────────────────────────────────────────────────

        private FloatingText Get()
        {
            if (_free.Count > 0) return _free.Pop();
            if (_active.Count + _free.Count < maxPoolSize) return CreateItem();
            return null; // exhausted
        }

        /// <summary>
        /// Builds a world-space TextMeshPro item at runtime so the system works
        /// with absolutely zero prefab setup. All items live under this pool root.
        /// Uses TextMeshPro (concrete) — TMP_Text is abstract and can't be AddComponent'd.
        /// </summary>
        private FloatingText CreateItem()
        {
            GameObject go = new GameObject("FloatingText", typeof(TextMeshPro), typeof(FloatingText));
            go.transform.SetParent(transform, false);
            go.SetActive(false);

            TextMeshPro txt = go.GetComponent<TextMeshPro>();
            if (font != null) txt.font = font;
            txt.fontSize = defaultFontSize;
            txt.alignment = TextAlignmentOptions.Center;
            txt.richText = false;
            txt.enableAutoSizing = false;
            txt.raycastTarget = false;

            // Billboard the text so it faces the camera. No per-frame script on the item.
            go.AddComponent<Billboard>();

            FloatingText ft = go.GetComponent<FloatingText>();
            ft.Configure(riseDistance);
            return ft;
        }
    }

    /// <summary>
    /// Tiny billboard helper: rotates a world-space object to face the main camera.
    /// No Update here either — we hook into LateUpdate so we run after the camera moves.
    /// </summary>
    public class Billboard : MonoBehaviour
    {
        private Camera _cam;

        private void Awake()
        {
            _cam = Camera.main;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            transform.rotation = _cam.transform.rotation;
        }
    }
}
