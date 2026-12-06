using System;
using UnityEngine;

namespace Blackbox.Runtime.Movement.CapsuleUtils {
    [Serializable]
    public class CrouchSettings {
        [Header("Dimensions")] [Min(0.01f)] public float standingHeight = 2f;

        [Min(0.01f)] public float crouchingHeight = 1.2f;

        [Header("Transition")] [Min(0.01f)] public float crouchSpeed = 8f;

        [Min(0.01f)] public float standSpeed = 8f;
    }
}