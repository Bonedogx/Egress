using System;
using UnityEngine;
using UnityEngine.Events;

namespace Blackbox.Runtime.Gameplay.AnimationEvents {
    [Serializable]
    public class AnimationEvent {
        #region Data
        public string eventName;
        [Tooltip("Name of the BlendTree child clips this event is gated to. Leave empty for non-blend-tree states")]
        public string targetClipName;
        [Range(0f, 1f), Tooltip("Minimum weight targetClipName must have for this event to fire. Ignored if Target Clip Name is empty.")]
        public float minWeight;
        public UnityEvent onAnimationEvent;
        public UnityEvent<float> onAnimationEventWeight;
        #endregion
    }
}