using System;
using UnityEngine;

namespace Blackbox.Runtime.Movement.VaultSystem {
    [Serializable]
    public class VaultSettings {
        [Header("Detection")] 
        [Min(0.1f)] public float detectionDistance = 1.5f;
        [Min(0.05f)] public float sphereCastRadius = 0.2f;

        [Header("Obstacle Height")] 
        [Min(0f)] public float minimumHeight = 0.3f;
        [Min(0f)] public float maximumHeight = 1.5f;

        [Header("Landing")] 
        [Min(0.1f)] public float landingDistance = 0.8f;
        [Min(0f)] public float landingClearance = 0.2f;

        [Header("Physics")]
        public LayerMask collisionMask = ~0;

        public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;
    }
}