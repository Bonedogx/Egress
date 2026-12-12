using UnityEngine;

namespace Egress.Scripts.Interaction.Core {
    public readonly struct InteractionContext {
        public readonly GameObject Actor;
        public readonly Transform ActorTransform;
        public readonly Transform InteractionPoint;

        public InteractionContext(GameObject actor, Transform interactionPoint) {
            Actor = actor;
            ActorTransform = actor != null ? actor.transform : null;
            InteractionPoint = interactionPoint;
        }
    }
}