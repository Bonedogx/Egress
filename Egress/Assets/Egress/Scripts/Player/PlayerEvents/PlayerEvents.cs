using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Targeting;

namespace Egress.Scripts.Player.PlayerEvents {
    public struct PlayerDiedEvent : IEvent {
    }

    public struct CombatStartedEvent : IEvent {
        public ICombatTarget Target;

        public CombatStartedEvent(ICombatTarget target) {
            Target = target;
        }
    }

    public struct CombatEndedEvent : IEvent {
    }
}