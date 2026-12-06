using System;
using UnityEngine;

namespace Blackbox.Runtime.Movement.LedgeSystem {
    [Serializable]
    public class LedgeHangSettings {
        [Header("Detection")] [Min(0.1f)] public float detectionDistance = 1.2f;
        [Min(0.05f)] public float sphereCastRadius = 0.15f;

        [Header("Ledge Height")] [Min(0f)] public float minimumLedgeHeight = 0.5f;
        [Min(0f)] public float maximumLedgeHeight = 2.5f;

        [Header("Hanging Position")] [Min(0f)] public float handHeight = 1.4f;
        [Min(0f)] public float wallOffset = 0.35f;
        [Min(0f)] public float topForwardOffset = 0.15f;

        [Header("Clearance")] [Min(0.01f)] public float clearanceRadius = 0.2f;
        [Min(0.01f)] public float clearanceHeight = 0.4f;

        [Header("Physics")] public LayerMask collisionMask = ~0;

        public QueryTriggerInteraction triggerInteraction =
            QueryTriggerInteraction.Ignore;
    }
}