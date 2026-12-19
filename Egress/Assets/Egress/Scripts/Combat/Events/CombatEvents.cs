using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Combat.Events {
    public struct HitEvent : IEvent {
        public float DamageAmount;
        public bool ShouldStun;
        public Vector3 HitOrigin;
        public ICombatTarget CombatTarget;

        public HitEvent(
            float damageAmount,
            bool shouldStun,
            Vector3 hitOrigin,
            ICombatTarget combatTarget
        ) {
            DamageAmount = damageAmount;
            ShouldStun = shouldStun;
            HitOrigin = hitOrigin;
            CombatTarget = combatTarget;
        }
    }
}