using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.AnimationEvents {
    public class AnimationEventReceiver : MonoBehaviour {
        #region Inspector Fields
        [SerializeField] private List<AnimationEvent> animationEvents = new();
        #endregion
        
        #region Public API
        public void OnAnimationEventTriggered(string eventName) => OnAnimationEventTriggered(eventName, 1f);
        
        public void OnAnimationEventTriggered(string eventName, float weight) {
            AnimationEvent matchingEvent = animationEvents.Find(se => se.eventName == eventName);
            if (matchingEvent == null) return;
            matchingEvent?.onAnimationEvent?.Invoke();
            matchingEvent?.onAnimationEventWeight?.Invoke(weight);
        }
        #endregion
    }
}