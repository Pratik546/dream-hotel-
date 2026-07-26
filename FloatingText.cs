using System.Collections;
using UnityEngine;
using TMPro;

namespace DreamHotel.UnlockSystem
{
    /// <summary>
    /// One floating-text item used by <see cref="FloatingTextPool"/>.
    /// Rises + fades + (optionally) grows, then returns itself to the pool.
    /// Driven by a single coroutine per item — no Update.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class FloatingText : MonoBehaviour
    {
        // Configured once by the pool. Keep as fields (not auto-props) so they
        // remain inspector-tweakable as defaults if someone hand-places one.
        [SerializeField] private float riseDistance = 1.2f;
        [SerializeField] private AnimationCurve fade = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        private TextMeshPro _text;
        private Coroutine _co;
        private FloatingTextPool _pool;

        private void Awake()
        {
            _text = GetComponent<TextMeshPro>();
        }

        /// <summary>Let the pool inject shared defaults at creation time.</summary>
        public void Configure(float rise) => riseDistance = rise;

        /// <summary>Configure and play. Returns the item to its pool when finished.</summary>
        public void Play(Vector3 worldPos, string message, Color color, float duration, float scale, FloatingTextPool pool)
        {
            _pool = pool;
            transform.position = worldPos;
            transform.localScale = Vector3.one * scale;

            _text.text = message;
            _text.color = color;
            _text.alpha = 1f;
            _text.enabled = true;

            gameObject.SetActive(true);

            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(Animate(duration));
        }

        private IEnumerator Animate(float duration)
        {
            Transform tf = transform;
            Vector3 start = tf.position;
            Vector3 end = start + Vector3.up * riseDistance;
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                tf.position = Vector3.Lerp(start, end, k);
                _text.alpha = fade.Evaluate(k);
                yield return null;
            }

            // Return to pool.
            _co = null;
            gameObject.SetActive(false);
            _pool?.Return(this);
        }
    }
}
