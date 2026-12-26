using UnityEngine;

namespace Ember
{
    /// <summary>
    /// Immutable description of one damage request.
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly GameObject source;
        public readonly int swingId;
        public readonly string attackId;
        public readonly int amount;
        public readonly Vector3 point;
        public readonly Vector3 direction;

        public DamageInfo(GameObject source, int swingId, string attackId, int amount, Vector3 point, Vector3 direction)
        {
            this.source = source;
            this.swingId = swingId;
            this.attackId = attackId;
            this.amount = amount;
            this.point = point;
            this.direction = direction;
        }
    }
}
