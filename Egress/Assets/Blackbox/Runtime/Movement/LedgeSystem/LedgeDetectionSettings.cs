using System;
using UnityEngine;

namespace Blackbox.Runtime.Movement.LedgeSystem {
    [Serializable]
    public class LedgeDetectionSettings {
        [Header("Wall Detection")] [Min(0f)] public float wallCheckHeight = 1.2f;

        [Min(0f)] public float wallCheckDistance = 0.8f;

        [Header("Ledge Detection")] [Min(0f)] public float topProbeHeight = 2.5f;

        [Min(0f)] public float topProbeForwardDistance = 0.25f;

        [Min(0f)] public float minLedgeHeight = 0.5f;

        [Min(0f)] public float maxLedgeHeight = 2.2f;

        [Range(0f, 90f)] public float maxSlopeAngle = 45f;

        [Header("Landing")] [Min(0f)] public float landingForwardOffset = 0.1f;

        [Min(0f)] public float clearancePadding = 0.02f;

        [Header("Physics")] public LayerMask collisionMask = ~0;

        public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;
    }
}