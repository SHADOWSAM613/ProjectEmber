using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Local freeze budget. It never changes Time.timeScale; PlayerController consumes it with unscaled time.
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        private float remaining;

        /// <summary>Tests can disable hit stop to measure pure combat numbers.</summary>
        public bool Enabled { get; set; } = true;

        public float Remaining => remaining;
        public bool IsActive => remaining > PlayerDodge.TimeEpsilon;

        /// <summary>Request a freeze. Multiple requests while active keep the longest budget.</summary>
        public void Request(float seconds)
        {
            if (!Enabled || seconds <= 0f)
            {
                return;
            }
            remaining = Mathf.Max(remaining, seconds);
        }

        /// <summary>Consumes unscaled time and returns how much of the freeze budget was used.</summary>
        public float Advance(float unscaledDt)
        {
            if (remaining <= 0f || unscaledDt <= 0f)
            {
                return 0f;
            }
            float used = Mathf.Min(remaining, unscaledDt);
            remaining -= used;
            if (remaining <= PlayerDodge.TimeEpsilon)
            {
                remaining = 0f;
            }
            return used;
        }

        public void ResetState()
        {
            remaining = 0f;
        }
    }
}
