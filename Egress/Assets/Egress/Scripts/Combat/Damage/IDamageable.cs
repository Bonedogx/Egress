namespace Egress.Scripts.Combat.Damage {
    /// <summary>
    /// Implemented by objects that can receive damage.
    /// Health, armor, enemies and destructible objects
    /// can provide their own damage-handling behavior.
    /// </summary>
    public interface IDamageable {
        bool CanReceiveDamage { get; }

        void ReceiveDamage(DamageInfo damageInfo);
    }
}