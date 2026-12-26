using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Immutable designer data for one attack segment. Runtime state never writes back into this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Ember/Attack Data", fileName = "Attack")]
    public sealed class AttackData : ScriptableObject
    {
        public enum SwingPattern
        {
            LeftToRight = 0,
            RightToLeft = 1,
            Wide = 2,
            FullCircle = 3
        }

        [SerializeField] private string attackId = "Light1";
        [SerializeField, Min(1)] private int damage = 20;
        [SerializeField, Min(0.001f)] private float windup = 0.10f;
        [SerializeField, Min(0.001f)] private float active = 0.10f;
        [SerializeField, Min(0.001f)] private float recovery = 0.18f;
        [SerializeField, Min(0.01f)] private float radius = 2.2f;
        [SerializeField, Range(1f, 360f)] private float angleDegrees = 110f;
        [SerializeField, Min(0f)] private float hitStopSeconds = 0.035f;
        [SerializeField] private SwingPattern swingPattern = SwingPattern.LeftToRight;

        public string AttackId => attackId;
        public int Damage => damage;
        public float Windup => windup;
        public float Active => active;
        public float Recovery => recovery;
        public float Radius => radius;
        public float AngleDegrees => angleDegrees;
        /// <summary>Dodge cancel becomes available exactly when the active window ends.</summary>
        public float CancelPoint => windup + active;
        public float HitStopSeconds => hitStopSeconds;
        public SwingPattern Pattern => swingPattern;
        public float HitWindowStart => windup;
        public float HitWindowEnd => windup + active;
        public float TotalDuration => windup + active + recovery;

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(attackId)) { error = "attackId is empty."; return false; }
            if (damage <= 0) { error = "damage must be positive."; return false; }
            if (windup <= 0f || active <= 0f || recovery <= 0f) { error = "windup/active/recovery must be positive."; return false; }
            if (radius <= 0f) { error = "radius must be positive."; return false; }
            if (angleDegrees <= 0f || angleDegrees > 360f) { error = "angle must be in (0, 360]."; return false; }
            if (hitStopSeconds < 0f) { error = "hitStopSeconds must be non-negative."; return false; }
            error = null;
            return true;
        }

        /// <summary>Editor/tests only: replace all fields and validate them.</summary>
        public void Configure(string id, int dmg, float windupSeconds, float activeSeconds, float recoverySeconds,
            float hitRadius, float angle, float hitStop, SwingPattern pattern)
        {
            attackId = id;
            damage = dmg;
            windup = windupSeconds;
            active = activeSeconds;
            recovery = recoverySeconds;
            radius = hitRadius;
            angleDegrees = angle;
            hitStopSeconds = hitStop;
            swingPattern = pattern;
            if (!IsValid(out string error))
            {
                throw new System.ArgumentOutOfRangeException(nameof(error), error);
            }
        }

        private void OnValidate()
        {
            if (!IsValid(out string error))
            {
                Debug.LogWarning("[AttackData] " + name + ": " + error, this);
            }
        }
    }
}
