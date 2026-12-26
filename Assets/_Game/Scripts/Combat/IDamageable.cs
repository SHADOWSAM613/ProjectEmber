namespace Ember
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        bool TryApplyDamage(in DamageInfo hit);
    }
}
