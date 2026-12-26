using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Dodge state, direction lock, invulnerability window and cooldown.
    /// All durations are measured from the dodge start (t = 0).
    /// </summary>
    public sealed class PlayerDodge : MonoBehaviour
    {
        public const float TimeEpsilon = 0.00001f;

        [SerializeField, Min(0.01f)] private float distance = 4f;
        [SerializeField, Min(0.01f)] private float duration = 0.25f;
        [SerializeField, Min(0.01f)] private float invulnerableDuration = 0.18f;
        [SerializeField, Min(0.01f)] private float cooldown = 0.80f;

        private float elapsed;
        private bool started;
        private Vector3 direction = Vector3.forward;

        public float Distance => distance;
        public float Duration => duration;
        public float InvulnerableDuration => invulnerableDuration;
        public float Cooldown => cooldown;
        public float Speed => distance / duration;

        public bool IsDodging => started && elapsed < duration - TimeEpsilon;
        public bool IsInvulnerable => started && elapsed < invulnerableDuration - TimeEpsilon;
        public bool CanStart => !started || elapsed >= cooldown - TimeEpsilon;

        public Vector3 Direction => direction;
        public float RemainingDuration => started ? Mathf.Max(0f, duration - elapsed) : 0f;
        public float CooldownRemaining => started ? Mathf.Max(0f, cooldown - elapsed) : 0f;

        private void Awake()
        {
            ValidateParameters();
            ResetDodge();
        }

        private void OnEnable()
        {
            ResetDodge();
        }

        private void OnDisable()
        {
            ResetDodge();
        }

        private void OnValidate()
        {
            distance = Mathf.Max(0.01f, distance);
            duration = Mathf.Max(0.01f, duration);
            invulnerableDuration = Mathf.Clamp(invulnerableDuration, 0.01f, duration);
            cooldown = Mathf.Max(cooldown, duration);
        }

        private bool ValidateParameters()
        {
            if (distance <= 0f || duration <= 0f || invulnerableDuration <= 0f || cooldown <= 0f)
            {
                Debug.LogError("[PlayerDodge] distance, duration, invulnerableDuration and cooldown must be positive.", this);
                return false;
            }
            if (invulnerableDuration > duration || duration > cooldown)
            {
                Debug.LogError("[PlayerDodge] Requires invulnerableDuration <= duration <= cooldown.", this);
                return false;
            }
            return true;
        }

        private void ResetDodge()
        {
            started = false;
            elapsed = 0f;
            direction = Vector3.forward;
        }

        /// <summary>Lab reset: cancels any dodge and clears cooldown.</summary>
        public void ResetState()
        {
            ResetDodge();
        }

        /// <summary>
        /// Starts a dodge when idle or when the cooldown has elapsed.
        /// Valid move input wins; otherwise the current facing is used. Direction is locked on XZ.
        /// </summary>
        public bool TryStart(Vector3 move, Vector3 facing)
        {
            if (!isActiveAndEnabled)
            {
                return false;
            }
            if (!CanStart)
            {
                return false;
            }

            Vector3 planar = new Vector3(move.x, 0f, move.z);
            if (planar.sqrMagnitude < 0.000001f)
            {
                planar = new Vector3(facing.x, 0f, facing.z);
            }
            if (planar.sqrMagnitude < 0.000001f)
            {
                planar = Vector3.forward;
            }

            direction = planar.normalized;
            started = true;
            elapsed = 0f;
            return true;
        }

        /// <summary>
        /// Advances game time. Non-positive seconds do not advance anything.
        /// </summary>
        public void Advance(float seconds)
        {
            if (!started || seconds <= 0f)
            {
                return;
            }
            elapsed = Mathf.Min(cooldown, elapsed + seconds);
        }
    }
}
