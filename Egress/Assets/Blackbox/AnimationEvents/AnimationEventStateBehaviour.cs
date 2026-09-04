using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.AnimationEvents {
    public class AnimationEventStateBehaviour : StateMachineBehaviour {
        #region Inspector Fields
        public List<BlendTreeAnimationEventEntry> events = new();
        #endregion
        
        #region Unity Lifecycle
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
            foreach (var e in events) e.hasTriggered = false;
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
            float currentTime = stateInfo.normalizedTime % 1f;
            AnimatorClipInfo[] clipInfos = null; //lazy load - only fetched if a gated events needs it

            foreach (var e in events) {
                if(e.hasTriggered || currentTime <= e.triggerTime) continue;

                float weight = 1f;
                if (!string.IsNullOrEmpty(e.targetClipName)) {
                    clipInfos ??= animator.GetCurrentAnimatorClipInfo(layerIndex);
                    weight = GetWeightForClip(clipInfos, e.targetClipName);
                    if (weight <= e.minWeight) continue; 
                }
                
                NotifyReceiver(animator, e.eventName, weight);
                e.hasTriggered = true;
            }
        }
        #endregion
        
        #region Private API

        private static float GetWeightForClip(AnimatorClipInfo[] clipInfo, string clipName) {
            foreach (var info in clipInfo) {
                if (info.clip != null && info.clip.name == clipName) return info.weight;
            }

            return 0f;
        }
        
        private void NotifyReceiver(Animator animator, string eventName, float weight) {
            AnimationEventReceiver receiver = animator.GetComponent<AnimationEventReceiver>();
            receiver?.OnAnimationEventTriggered(eventName, weight);
        }
        #endregion
    }
}