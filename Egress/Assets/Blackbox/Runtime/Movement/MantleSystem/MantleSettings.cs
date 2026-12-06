using System;
using UnityEngine;

namespace Blackbox.Runtime.Movement.MantleSystem {
    [Serializable]
    public class MantleSettings {
        [Header("Movement")]
        [Min(0.01f)]
        public float duration = 0.5f;

        [Min(0f)]
        public float arcHeight = 0.5f;
    }
}