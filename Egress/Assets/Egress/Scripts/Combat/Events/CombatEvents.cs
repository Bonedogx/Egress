using Blackbox.Runtime.Services.EventBus;
using UnityEngine;

namespace Egress.Scripts.Combat.Events {
    public struct HitEvent : IEvent {
        public float DamageAmount;
        public bool ShouldStun;
        public Vector3 hitOrigin;

        public HitEvent(float damageAmount, bool shouldStun, Vector3 origin) {
            DamageAmount = damageAmount;
            ShouldStun = shouldStun;
            hitOrigin = origin;
        }
    }
}