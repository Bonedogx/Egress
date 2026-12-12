
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerAnimationGraph {
        #region Private Fields
        private PlayableGraph _graph;

        private AnimationMixerPlayable _rootMixer;
        private AnimationMixerPlayable _locomotionMixer;
        private AnimationMixerPlayable _airborneMixer;

        private AnimationClipPlayable _jumpPlayable;
        private AnimationClipPlayable _fallPlayable;
        private AnimationClipPlayable _mantlePlayable;

        // Root branch weights:
        // X = Locomotion
        // Y = Airborne
        // Z = Mantle
        private Vector3 _branchWeights;
        private Vector3 _transitionStartWeights;
        private Vector3 _targetBranchWeights;

        private float _branchBlendProgress;

        private const float BranchBlendDuration = 0.15f;
        #endregion
        
        #region Public Properties
        public bool IsValid => _graph.IsValid();
        #endregion
        
        #region Public API

        public void Initialize(Animator animator, PlayerAnimationSet animationSet) {
            Dispose();

            if (animator == null || animationSet == null) {
                CustomLogger.LogError(true,
                    "PlayerAnimationGraph requires an Animator and AnimationSet.");
                return;
            }

            AnimationClip idleClip =
                animationSet.idle1 != null ? animationSet.idle1 :
                animationSet.idle2 != null ? animationSet.idle2 :
                animationSet.idle3;

            if (idleClip == null ||
                animationSet.walkForward == null ||
                animationSet.runForward == null) {
                Debug.LogError("Locomotion clips are missing.");
                return;
            }

            if (animationSet.jumping == null ||
                animationSet.falling == null) {
                Debug.LogError("Jumping and falling clips must be assigned.");
                return;
            }

            if (animationSet.mantle == null) {
                Debug.LogError("Mantle clip must be assigned.");
                return;
            }

            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            // Root:
            // 0 = Locomotion
            // 1 = Airborne
            // 2 = Mantle
            _rootMixer = AnimationMixerPlayable.Create(_graph, 3);

            // Locomotion:
            // 0 = Idle
            // 1 = Walk
            // 2 = Run
            _locomotionMixer = AnimationMixerPlayable.Create(_graph, 3);

            // Airborne:
            // 0 = Jumping
            // 1 = Falling
            _airborneMixer = AnimationMixerPlayable.Create(_graph, 2);

            // Create locomotion clips.
            ConnectClip(idleClip, _locomotionMixer, 0);
            ConnectClip(animationSet.walkForward, _locomotionMixer, 1);
            ConnectClip(animationSet.runForward, _locomotionMixer, 2);

            // Create airborne clips.
            _jumpPlayable = AnimationClipPlayable.Create(
                _graph, animationSet.jumping);

            _fallPlayable = AnimationClipPlayable.Create(
                _graph, animationSet.falling);

            _graph.Connect(_jumpPlayable, 0, _airborneMixer, 0);
            _graph.Connect(_fallPlayable, 0, _airborneMixer, 1);

            _airborneMixer.SetInputWeight(0, 1f);
            _airborneMixer.SetInputWeight(1, 0f);

            // Create mantle clip.
            _mantlePlayable = AnimationClipPlayable.Create(
                _graph, animationSet.mantle);

            _mantlePlayable.SetTime(0);
            _mantlePlayable.SetDone(false);

            // Connect all branches to the root mixer.
            _graph.Connect(_locomotionMixer, 0, _rootMixer, 0);
            _graph.Connect(_airborneMixer, 0, _rootMixer, 1);
            _graph.Connect(_mantlePlayable, 0, _rootMixer, 2);

            // Start with locomotion active.
            _branchWeights = Vector3.right;
            _transitionStartWeights = Vector3.right;
            _targetBranchWeights = Vector3.right;
            _branchBlendProgress = 1f;

            ApplyBranchWeights();

            // Output graph to character.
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

        public void Update(float deltaTime) {
            if (!IsValid)
                return;

            if (_branchBlendProgress >= 1f)
                return;

            _branchBlendProgress = Mathf.MoveTowards(
                _branchBlendProgress,
                1f,
                deltaTime / BranchBlendDuration
            );

            _branchWeights = Vector3.Lerp(
                _transitionStartWeights,
                _targetBranchWeights,
                _branchBlendProgress
            );

            ApplyBranchWeights();
        }

        public void PlayJumping() {
            if (!IsValid)
                return;

            _jumpPlayable.SetTime(0);

            _airborneMixer.SetInputWeight(0, 1f);
            _airborneMixer.SetInputWeight(1, 0f);

            TransitionToBranch(Vector3.up);
        }

        public void PlayFalling() {
            if (!IsValid)
                return;

            _fallPlayable.SetTime(0);

            _airborneMixer.SetInputWeight(0, 0f);
            _airborneMixer.SetInputWeight(1, 1f);

            TransitionToBranch(Vector3.up);
        }

        public void PlayMantle() {
            if (!IsValid)
                return;

            _mantlePlayable.SetTime(0);
            _mantlePlayable.SetDone(false);

            TransitionToBranch(Vector3.forward);
        }

        public void PlayLocomotion() {
            if (!IsValid)
                return;

            TransitionToBranch(Vector3.right);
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
            _airborneMixer = default;

            _jumpPlayable = default;
            _fallPlayable = default;
            _mantlePlayable = default;

            _branchWeights = Vector3.zero;
            _transitionStartWeights = Vector3.zero;
            _targetBranchWeights = Vector3.zero;
            _branchBlendProgress = 0f;
        }

        #endregion

        #region Private API

        private void TransitionToBranch(Vector3 targetWeights) {
            if (_targetBranchWeights == targetWeights)
                return;

            _transitionStartWeights = _branchWeights;
            _targetBranchWeights = targetWeights;
            _branchBlendProgress = 0f;
        }

        private void ApplyBranchWeights() {
            _rootMixer.SetInputWeight(0, _branchWeights.x);
            _rootMixer.SetInputWeight(1, _branchWeights.y);
            _rootMixer.SetInputWeight(2, _branchWeights.z);
        }

        private void ConnectClip(
            AnimationClip clip,
            AnimationMixerPlayable mixer,
            int inputIndex
        ) {
            AnimationClipPlayable playable =
                AnimationClipPlayable.Create(_graph, clip);

            _graph.Connect(playable, 0, mixer, inputIndex);
            mixer.SetInputWeight(inputIndex, 0f);
        }

        #endregion
    }
}
