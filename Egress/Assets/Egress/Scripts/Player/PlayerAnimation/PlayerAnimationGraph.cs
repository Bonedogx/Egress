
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
        private AnimationMixerPlayable _crouchMixer;

        private AnimationClipPlayable _jumpPlayable;
        private AnimationClipPlayable _fallPlayable;
        private AnimationClipPlayable _mantlePlayable;

        private AnimationClipPlayable _crouchIdlePlayable;
        private AnimationClipPlayable _crouchWalkPlayable;

        // Root branch weights:
        // X = Locomotion
        // Y = Airborne
        // Z = Mantle
        // W = Crouching

        private static readonly Vector4 LocomotionBranch =
            new Vector4(1f, 0f, 0f, 0f);

        private static readonly Vector4 AirborneBranch =
            new Vector4(0f, 1f, 0f, 0f);

        private static readonly Vector4 MantleBranch =
            new Vector4(0f, 0f, 1f, 0f);

        private static readonly Vector4 CrouchBranch =
            new Vector4(0f, 0f, 0f, 1f);

        private Vector4 _branchWeights;
        private Vector4 _transitionStartWeights;
        private Vector4 _targetBranchWeights;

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

            if (animationSet.crouchIdle == null ||
                animationSet.crouchWalk == null) {
                Debug.LogError("Crouching clips must be assigned.");
                return;
            }

            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            // Root:
            // 0 = Locomotion
            // 1 = Airborne
            // 2 = Mantle
            // 3 = Crouching
            _rootMixer = AnimationMixerPlayable.Create(_graph, 4);

            // Locomotion:
            // 0 = Idle
            // 1 = Walk
            // 2 = Run
            _locomotionMixer = AnimationMixerPlayable.Create(_graph, 3);

            // Airborne:
            // 0 = Jumping
            // 1 = Falling
            _airborneMixer = AnimationMixerPlayable.Create(_graph, 2);

            // Crouching:
            // 0 = Crouch Idle
            // 1 = Crouch Walk
            _crouchMixer = AnimationMixerPlayable.Create(_graph, 2);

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

            // Create crouching clips.
            _crouchIdlePlayable = AnimationClipPlayable.Create(
                _graph, animationSet.crouchIdle);

            _crouchWalkPlayable = AnimationClipPlayable.Create(
                _graph, animationSet.crouchWalk);

            _graph.Connect(_crouchIdlePlayable, 0, _crouchMixer, 0);
            _graph.Connect(_crouchWalkPlayable, 0, _crouchMixer, 1);

            _crouchMixer.SetInputWeight(0, 1f);
            _crouchMixer.SetInputWeight(1, 0f);

            // Connect branches to root.
            _graph.Connect(_locomotionMixer, 0, _rootMixer, 0);
            _graph.Connect(_airborneMixer, 0, _rootMixer, 1);
            _graph.Connect(_mantlePlayable, 0, _rootMixer, 2);
            _graph.Connect(_crouchMixer, 0, _rootMixer, 3);

            // Start with locomotion active.
            _branchWeights = LocomotionBranch;
            _transitionStartWeights = LocomotionBranch;
            _targetBranchWeights = LocomotionBranch;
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
            UpdateCrouching(0f, 1f);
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

            _branchWeights = Vector4.Lerp(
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

            TransitionToBranch(AirborneBranch);
        }

        public void PlayFalling() {
            if (!IsValid)
                return;

            _fallPlayable.SetTime(0);

            _airborneMixer.SetInputWeight(0, 0f);
            _airborneMixer.SetInputWeight(1, 1f);

            TransitionToBranch(AirborneBranch);
        }

        public void PlayMantle() {
            if (!IsValid)
                return;

            _mantlePlayable.SetTime(0);
            _mantlePlayable.SetDone(false);

            TransitionToBranch(MantleBranch);
        }

        public void PlayCrouching() {
            if (!IsValid)
                return;

            _crouchIdlePlayable.SetTime(0);
            _crouchWalkPlayable.SetTime(0);

            TransitionToBranch(CrouchBranch);
        }

        public void PlayLocomotion() {
            if (!IsValid)
                return;

            TransitionToBranch(LocomotionBranch);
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

        public void UpdateCrouching(
            float horizontalSpeed,
            float crouchSpeed
        ) {
            if (!IsValid)
                return;

            crouchSpeed = Mathf.Max(crouchSpeed, 0.01f);

            float speed = Mathf.Max(0f, horizontalSpeed);

            float walkWeight = Mathf.InverseLerp(
                0f,
                crouchSpeed,
                speed
            );

            float idleWeight = 1f - walkWeight;

            _crouchMixer.SetInputWeight(0, idleWeight);
            _crouchMixer.SetInputWeight(1, walkWeight);
        }

        public void Dispose() {
            if (_graph.IsValid())
                _graph.Destroy();

            _rootMixer = default;
            _locomotionMixer = default;
            _airborneMixer = default;
            _crouchMixer = default;

            _jumpPlayable = default;
            _fallPlayable = default;
            _mantlePlayable = default;

            _crouchIdlePlayable = default;
            _crouchWalkPlayable = default;

            _branchWeights = Vector4.zero;
            _transitionStartWeights = Vector4.zero;
            _targetBranchWeights = Vector4.zero;
            _branchBlendProgress = 0f;
        }

        #endregion

        #region Private API

        private void TransitionToBranch(Vector4 targetWeights) {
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
            _rootMixer.SetInputWeight(3, _branchWeights.w);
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
