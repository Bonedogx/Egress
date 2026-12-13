using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Targeting;

namespace Egress.Scripts.Combat.Events {
    public struct CombatTargetChangedEvent : IEvent {
        public readonly CombatTargeter Targeter;
        public readonly ICombatTarget PreviousTarget;
        public readonly ICombatTarget CurrentTarget;

        public CombatTargetChangedEvent(
            CombatTargeter targeter,
            ICombatTarget previousTarget,
            ICombatTarget currentTarget
        ) {
            Targeter = targeter;
            PreviousTarget = previousTarget;
            CurrentTarget = currentTarget;
        }
    }
}