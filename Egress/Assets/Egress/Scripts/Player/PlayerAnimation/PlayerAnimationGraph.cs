
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerAnimationGraph {
        private PlayableGraph _graph;

        private AnimationMixerPlayable _rootMixer;
        private AnimationMixerPlayable _locomotionMixer;

        public bool IsValid => _graph.IsValid();

        #region Public API

        public void Initialize(Animator animator, PlayerAnimationSet animationSet) {
            Dispose();

            if (animator == null) {
                CustomLogger.LogError(true, "PlayerAnimationGraph requires an Animator.");
                return;
            }

            if (animationSet == null) {
                CustomLogger.LogError(true,"PlayerAnimationGraph requires a PlayerAnimationSet.");
                return;
            }

            AnimationClip idleClip =
                animationSet.idle1 != null ? animationSet.idle1 :
                animationSet.idle2 != null ? animationSet.idle2 :
                animationSet.idle3;

            if (idleClip == null ||
                animationSet.walkForward == null ||
                animationSet.runForward == null) {

                Debug.LogError(
                    "PlayerAnimationGraph requires an idle, walk forward, and run forward clip."
                );
                return;
            }

            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            // Root mixer will eventually combine all animation branches.
            _rootMixer = AnimationMixerPlayable.Create(_graph, 1);

            // Locomotion mixer:
            // 0 = Idle
            // 1 = Walk
            // 2 = Run
            _locomotionMixer = AnimationMixerPlayable.Create(_graph, 3);

            ConnectClip(idleClip, 0);
            ConnectClip(animationSet.walkForward, 1);
            ConnectClip(animationSet.runForward, 2);

            // Connect locomotion to the root mixer.
            _graph.Connect(_locomotionMixer, 0, _rootMixer, 0);
            _rootMixer.SetInputWeight(0, 1f);

            // Output the root mixer to the character.
            AnimationPlayableOutput output =
                AnimationPlayableOutput.Create(
                    _graph,
                    "Player Animation Output",
                    animator
                );

            output.SetSourcePlayable(_rootMixer);

            _graph.Play();

            UpdateLocomotion(0f, 1f, 2f);
        }

        public void UpdateLocomotion(float horizontalSpeed, float walkSpeed, float sprintSpeed) {
            if (!IsValid) return;

            walkSpeed = Mathf.Max(walkSpeed, 0.01f);
            sprintSpeed = Mathf.Max(sprintSpeed, walkSpeed + 0.01f);

            float speed = Mathf.Max(0f, horizontalSpeed);

            float idleWeight;
            float walkWeight;
            float runWeight;

            if (speed <= walkSpeed) {
                float blend = Mathf.InverseLerp(0f, walkSpeed, speed);

                idleWeight = 1f - blend;
                walkWeight = blend;
                runWeight = 0f;
            }
            else {
                float blend = Mathf.InverseLerp(
                    walkSpeed,
                    sprintSpeed,
                    speed
                );

                idleWeight = 0f;
                walkWeight = 1f - blend;
                runWeight = blend;
            }

            _locomotionMixer.SetInputWeight(0, idleWeight);
            _locomotionMixer.SetInputWeight(1, walkWeight);
            _locomotionMixer.SetInputWeight(2, runWeight);
        }

        public void Dispose() {
            if (_graph.IsValid())
                _graph.Destroy();

            _rootMixer = default;
            _locomotionMixer = default;
        }

        #endregion

        #region Private API

        private void ConnectClip(AnimationClip clip, int inputIndex) {
            AnimationClipPlayable playable =
                AnimationClipPlayable.Create(_graph, clip);

            _graph.Connect(playable, 0, _locomotionMixer, inputIndex);
            _locomotionMixer.SetInputWeight(inputIndex, 0f);
        }

        #endregion
    }
}
