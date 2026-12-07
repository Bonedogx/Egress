using System;
using UnityEngine;

namespace Blackbox.Runtime.Movement.GrappleSystem {
    [Serializable]
    public class GrappleSettings {
        [Header("Swing")]
        [Min(0f)] public float gravityMultiplier = 1f;
        [Min(0f)] public float airDrag = 0.1f;

        [Header("Rope")]
        [Min(0.1f)] public float ropeLength = 10f;
        [Min(0f)] public float ropeSlack = 0.05f;

        [Header("Control")]
        [Min(0f)] public float swingAcceleration = 10f;
    }
}