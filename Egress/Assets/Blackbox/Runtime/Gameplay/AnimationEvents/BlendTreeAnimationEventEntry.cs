using System;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.AnimationEvents {
    [Serializable]
    public class BlendTreeAnimationEventEntry {
        #region Data
        public string eventName;
        [Range(0f, 1f)] public float triggerTime;
        [Tooltip("Name of the BlendTree child clip this must be blending towards to fire. Leave empty for plain states")]
        public string targetClipName;
        [Range(0f, 1f)] public float minWeight = 0.5f;
        [NonSerialized] public bool hasTriggered;
        #endregion
    }
}