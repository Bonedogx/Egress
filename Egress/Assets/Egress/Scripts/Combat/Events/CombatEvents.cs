using UnityEngine;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Hitboxes;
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

    public struct CombatAttackRequestedEvent : IEvent {
        public readonly Transform Attacker;
        public readonly ICombatTarget Target;

        public CombatAttackRequestedEvent(
            Transform attacker,
            ICombatTarget target
        ) {
            Attacker = attacker;
            Target = target;
        }
    }

    public struct CombatAttackAcceptedEvent : IEvent {
        public readonly Transform Attacker;
        public readonly ICombatTarget Target;

        public CombatAttackAcceptedEvent(
            Transform attacker,
            ICombatTarget target
        ) {
            Attacker = attacker;
            Target = target;
        }
    }

    public struct CombatHitDetectedEvent : IEvent {
        public readonly Transform Attacker;
        public readonly ICombatTarget Target;
        public readonly Hurtbox Hurtbox;
        public readonly Vector3 HitPoint;
        public readonly Vector3 HitDirection;

        public CombatHitDetectedEvent(
            Transform attacker,
            ICombatTarget target,
            Hurtbox hurtbox,
            Vector3 hitPoint,
            Vector3 hitDirection
        ) {
            Attacker = attacker;
            Target = target;
            Hurtbox = hurtbox;
            HitPoint = hitPoint;
            HitDirection = hitDirection;
        }
    }
    
    public struct CombatAttackCompletedEvent : IEvent {
        public readonly Transform Attacker;
        public readonly ICombatTarget Target;

        public CombatAttackCompletedEvent(
            Transform attacker,
            ICombatTarget target
        ) {
            Attacker = attacker;
            Target = target;
        }
    }
}