using System.Collections;
using UnityEngine;

namespace DreamHotel.UnlockSystem
{
    /// <summary>
    /// A single money bill that flies from the player to the unlock pad along a
    /// curved (parabolic) path. Purely visual — the actual cost has already been
    /// deducted by <see cref="UnlockPad"/> before this is spawned.
    ///
    /// Uses a coroutine (no Update, no allocations). The GameObject is destroyed
    /// when the flight finishes, so there are no leaks. Optional small rotation
    /// gives the bill a coin-spin feel.
    /// </summary>
    public class UnlockMoney : MonoBehaviour
    {
        [Tooltip("Seconds the bill takes to reach the pad.")]
        [SerializeField] private float flightDuration = 0.25f;

        [Tooltip("Peak height (world units) of the arc above the straight line.")]
        [SerializeField] private float arcHeight = 1.25f;

        [Tooltip("Spin speed on the bill's up axis, deg/sec. 0 = no spin.")]
        [SerializeField] private float spinSpeed = 720f;

        private Vector3 _start;
        private Vector3 _end;

        /// <summary>Begin the flight. Returns nothing; the bill self-destructs on arrival.</summary>
        public void Fly(Vector3 from, Vector3 to)
        {
            _start = from;
            _end = to;
            gameObject.SetActive(true);
            StartCoroutine(FlightRoutine());
        }

        private IEnumerator FlightRoutine()
        {
            float t = 0f;
            // Cache to avoid per-frame property reads.
            Transform tf = transform;
            Vector3 dir = _end - _start;
            float horizontalDist = new Vector2(dir.x, dir.z).magnitude;

            // Make the bill face the direction of travel.
            if (horizontalDist > 0.001f)
                tf.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            while (t < flightDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / flightDuration);

                // Straight-line interpolation for X/Z...
                Vector3 pos = Vector3.Lerp(_start, _end, k);
                // ...then lift on Y using a parabola (4h·k·(1-k) peaks at k=0.5).
                pos.y += arcHeight * 4f * k * (1f - k);

                tf.position = pos;

                if (spinSpeed > 0f)
                    tf.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);

                yield return null;
            }

            // Snap exactly to the target so it always lands cleanly.
            tf.position = _end;
            Destroy(gameObject);
        }
    }
}
