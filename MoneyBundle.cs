using System.Collections;
using UnityEngine;

namespace DreamHotel.MoneyStackSystem
{
    /// <summary>
    /// A single money bundle on a table.
    ///
    /// Lifecycle (all coroutine-driven, no Update):
    ///   1. <see cref="Spawn"/>      -> scale-in pop + a gentle continuous bob/spin
    ///   2. (sits on the stack until a player collects it)
    ///   3. <see cref="Collect"/>    -> jump-arc toward the player, shrink, then
    ///                                  <see cref="MoneyStackPool.Return"/> it.
    ///
    /// The bundle never manages its own state machine — <see cref="MoneyStack"/>
    /// positions it and decides when to collect. The bundle only animates.
    /// </summary>
    public class MoneyBundle : MonoBehaviour
    {
        [Header("Spawn Animation")]
        [SerializeField] private float spawnScaleDuration = 0.18f;

        [Header("Idle (Waiting On Table)")]
        [Tooltip("Continuous vertical bob amplitude.")]
        [SerializeField] private float bobAmplitude = 0.04f;
        [Tooltip("Continuous vertical bob speed.")]
        [SerializeField] private float bobSpeed = 3f;
        [Tooltip("Slow spin while waiting, deg/sec.")]
        [SerializeField] private float idleSpinSpeed = 45f;

        [Header("Collect Animation")]
        [Tooltip("Arc peak height above the straight player-line.")]
        [SerializeField] private float collectArcHeight = 1.2f;
        [Tooltip("Seconds to fly to the player.")]
        [SerializeField] private float collectDuration = 0.22f;

        private IMoneyBundlePool _pool;
        private Coroutine _idleCo;
        private Coroutine _animCo;
        private Vector3 _baseLocalPos;
        private bool _collecting;

        /// <summary>Wires the pool reference so the bundle knows where to return.</summary>
        public void SetPool(IMoneyBundlePool pool) => _pool = pool;

        /// <summary>Local position the stack assigned; the idle bob oscillates around it.</summary>
        public void SetBaseLocalPos(Vector3 localPos)
        {
            _baseLocalPos = localPos;
            transform.localPosition = localPos;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  SPAWN
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Scale-in pop then settle into the idle bob+spin loop.</summary>
        public void Spawn()
        {
            _collecting = false;
            gameObject.SetActive(true);
            transform.localScale = Vector3.zero;

            CancelAnimation();
            _animCo = StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            // Pop scale 0 -> 1 with a slight overshoot (ease-out-back).
            float t = 0f;
            while (t < spawnScaleDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / spawnScaleDuration);
                transform.localScale = Vector3.one * EaseOutBack(k);
                yield return null;
            }
            transform.localScale = Vector3.one;

            _animCo = null;
            StartIdle();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  IDLE  (bob + spin while waiting on the table)
        // ─────────────────────────────────────────────────────────────────────

        private void StartIdle()
        {
            if (_collecting) return;
            if (_idleCo != null) StopCoroutine(_idleCo);
            _idleCo = StartCoroutine(IdleRoutine());
        }

        private IEnumerator IdleRoutine()
        {
            // Cache to avoid per-frame property reads.
            Transform t = transform;
            float phase = Random.value * Mathf.PI * 2f; // desync bundles visually

            while (!_collecting)
            {
                // Bob around the base local position assigned by the stack.
                float bob = Mathf.Sin((Time.time + phase) * bobSpeed) * bobAmplitude;
                Vector3 p = _baseLocalPos;
                p.y += bob;
                t.localPosition = p;

                // Slow spin so the stack feels alive.
                t.Rotate(Vector3.up, idleSpinSpeed * Time.deltaTime, Space.World);
                yield return null;
            }

            _idleCo = null;
        }

        // ─────────────────────────────────────────────────────────────────────
        //  COLLECT  (jump-arc toward the player, then shrink)
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Fly to the player. On arrival, returns itself to the pool.</summary>
        public void Collect(Vector3 playerPos, System.Action onArrived = null)
        {
            if (_collecting) return;
            _collecting = true;

            // Stop the bob/spin so it does not fight the flight.
            if (_idleCo != null) { StopCoroutine(_idleCo); _idleCo = null; }
            if (_animCo != null) { StopCoroutine(_animCo); _animCo = null; }

            gameObject.SetActive(true);
            _animCo = StartCoroutine(CollectRoutine(playerPos, onArrived));
        }

        private IEnumerator CollectRoutine(Vector3 playerPos, System.Action onArrived)
        {
            Transform t = transform;
            Vector3 start = t.position;
            Vector3 end = playerPos;
            float duration = Mathf.Max(0.01f, collectDuration);
            float time = 0f;

            while (time < duration)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);

                // Straight-line X/Z, parabolic Y (peak at k=0.5).
                Vector3 pos = Vector3.Lerp(start, end, k);
                pos.y += collectArcHeight * 4f * k * (1f - k);
                t.position = pos;

                // Shrink toward the end so it disappears into the player.
                t.localScale = Vector3.one * (1f - k * 0.85f);

                yield return null;
            }

            onArrived?.Invoke();

            // Hand back to the pool (no Destroy churn).
            _collecting = false;
            transform.localScale = Vector3.one;
            if (_pool != null)
                _pool.Return(this);
            else
                Destroy(gameObject); // safety net if pool was destroyed
        }

        // ─────────────────────────────────────────────────────────────────────
        //  CONTROL
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Stops every running animation immediately. Called by the pool on return.</summary>
        public void CancelAnimation()
        {
            if (_idleCo != null) { StopCoroutine(_idleCo); _idleCo = null; }
            if (_animCo != null) { StopCoroutine(_animCo); _animCo = null; }
            _collecting = false;
        }

        /// <summary>Standard ease-out-back curve for a satisfying overshoot.</summary>
        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
