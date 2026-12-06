using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.AnimationEvents {
    public class AnimationEventStateBehaviour : StateMachineBehaviour {
        #region Inspector Fields
        public List<BlendTreeAnimationEventEntry> events = new();
        #endregion

        #region Private Fields
        private readonly List<AnimatorClipInfo> clipInfoBuffer = new();
        private readonly Dictionary<AnimationClip, string> clipNames = new();
        private float previousTime;
        #endregion

        #region Unity Lifecycle
        
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
            previousTime = (stateInfo.normalizedTime % 1f) - 0.001f;
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
            float currentTime = stateInfo.normalizedTime % 1f;
            bool wrapped = currentTime < previousTime;
            bool clipInfoFetched = false;

            foreach (var e in events) {
                float t = e.triggerTime;

                bool crossed = wrapped
                    ? (t > previousTime || t <= currentTime)   // looped this frame
                    : (t > previousTime && t <= currentTime);  // normal forward step

                if (!crossed) continue;

                float weight = 1f;
                if (!string.IsNullOrEmpty(e.targetClipName)) {
                    if (!clipInfoFetched) {
                        animator.GetCurrentAnimatorClipInfo(layerIndex, clipInfoBuffer);
                        clipInfoFetched = true;
                    }

                    weight = GetWeightForClip(e.targetClipName);
                    if (weight <= e.minWeight) continue;
                }

                NotifyReceiver(animator, e.eventName, weight);
            }

            previousTime = currentTime;
        }
        
        #endregion

        #region Private API
        
        private float GetWeightForClip(string clipName) {
            for (int i = 0; i < clipInfoBuffer.Count; i++) {
                AnimatorClipInfo info = clipInfoBuffer[i];
                if (info.clip != null && NameOf(info.clip) == clipName) return info.weight;
            }

            return 0f;
        }

        private string NameOf(AnimationClip clip) {
            if (!clipNames.TryGetValue(clip, out string cachedName)) {
                cachedName = clip.name;
                clipNames[clip] = cachedName;
            }

            return cachedName;
        }

        private void NotifyReceiver(Animator animator, string eventName, float weight) {
            AnimationEventReceiver receiver = animator.GetComponent<AnimationEventReceiver>();
            receiver?.OnAnimationEventTriggered(eventName, weight);
        }
        
        #endregion
    }
}