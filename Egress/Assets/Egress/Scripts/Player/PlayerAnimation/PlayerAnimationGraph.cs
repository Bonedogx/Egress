using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerAnimationGraph {
        private PlayableGraph _graph;
        
        private AnimationMixerPlayable _rootMixer;
        private AnimationMixerPlayable _locomotionMixer;

        private Animator _animator;
        
        public bool IsValid => _graph.IsValid();
        
        #region Public API
        public void Initialize(Animator animator, PlayerAnimationSet animationSet) {
            if (animator == null) {
                CustomLogger.LogError(true, "PlayerAnimationGraph requires an Animator");
                return;
            }

            if (animationSet == null) {
                CustomLogger.LogError(true, "PlayerAnimationSet requires a PlayerAnimationSet");
                return;
            }
            
            _animator = animator;
            
            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            _rootMixer = AnimationMixerPlayable.Create(_graph, 3);
            
            //Mixer 0 = Idle, 1 = Walk, 2 = Run
            AnimationClip idleClip 
                = animationSet.idle1 != null ? animationSet.idle1 
                : animationSet.idle2 != null ? animationSet.idle2 
                : animationSet.idle3;

            ConnectClip(idleClip, 0);
            ConnectClip(animationSet.walkForward, 1);
            ConnectClip(animationSet.runForward, 2);
            
            _graph.Connect(_locomotionMixer, 0, _rootMixer, 0);
            _rootMixer.SetInputWeight(0, 1f);

            AnimationPlayableOutput output 
                = AnimationPlayableOutput.Create(_graph, "Player Animation Output", animator);

            output.SetSourcePlayable(_rootMixer);

            _graph.Play();

            // Start with the idle pose.
            UpdateLocomotion(0f, 1f, 2f);
        }
        
        public void UpdateLocomotion(
            float horizontalSpeed,
            float walkSpeed,
            float sprintSpeed
        ) {
            if (!IsValid)
                return;

            walkSpeed = Mathf.Max(walkSpeed, 0.01f);
            sprintSpeed = Mathf.Max(sprintSpeed, walkSpeed + 0.01f);

            float speed = Mathf.Max(0f, horizontalSpeed);

            float idleWeight;
            float walkWeight;
            float runWeight;

            if (speed <= walkSpeed) {
                float walkBlend = Mathf.InverseLerp(0f, walkSpeed, speed);

                idleWeight = 1f - walkBlend;
                walkWeight = walkBlend;
                runWeight = 0f;
            }
            else {
                float runBlend = Mathf.InverseLerp(
                    walkSpeed,
                    sprintSpeed,
                    speed
                );

                idleWeight = 0f;
                walkWeight = 1f - runBlend;
                runWeight = runBlend;
            }

            _locomotionMixer.SetInputWeight(0, idleWeight);
            _locomotionMixer.SetInputWeight(1, walkWeight);
            _locomotionMixer.SetInputWeight(2, runWeight);
        }

        public void Dispose() {
            if (_graph.IsValid()) {
                _graph.Destroy();
            }
            
            _animator = null;
        }
        #endregion
        
        #region Private API
        private void ConnectClip(AnimationClip clip, int inputIndex) {
            if (clip == null) {
                CustomLogger.LogError(true, "No Animation assigned to locomotion input ");
                return;
            }
            
            AnimationClipPlayable clipPlayable =
                AnimationClipPlayable.Create(_graph, clip);

            _graph.Connect(clipPlayable, 0, _locomotionMixer, inputIndex);
            _locomotionMixer.SetInputWeight(inputIndex, 0f);
        }
        #endregion
    }
}