
using System;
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
        private AnimationMixerPlayable _groundedLowMixer;

        private AnimationClipPlayable _jumpPlayable;
        private AnimationClipPlayable _fallPlayable;
        private AnimationClipPlayable _mantlePlayable;

        private AnimationClipPlayable _crouchIdlePlayable;
        private AnimationClipPlayable _crouchWalkPlayable;

        private AnimationClipPlayable _slideStartPlayable;
        private AnimationClipPlayable _slideLoopPlayable;
        private AnimationClipPlayable _slideExitPlayable;

        private AnimationClipPlayable _deathPlayable;
        private AnimationClipPlayable _attackPlayable;

        private float _deathDuration;
        private float _deathWeight;
        private float _deathStartWeight;
        private float _deathTargetWeight;

        private float _slideStartDuration;
        private float _slideExitDuration;

        private float _attackDuration;
        private float _attackImpactTime;
        private float _attackImpactNormalizedTime;
        private bool _attackImpactFired;

        private bool _isDeathPlaying;
        private bool _isSlideActive;
        private bool _isSlideStarting;
        private bool _isSlideExiting;
        private bool _slideExitToCrouching;

        private bool _isAttackPlaying;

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

        public bool IsAttackPlaying => _isAttackPlaying;

        #endregion
        
        #region Public Events
        
        public event Action AttackImpact;
        
        #endregion

        #region Initialization

        public void Initialize(Animator animator, PlayerAnimationSet animationSet) {
            Dispose();

            if (animator == null || animationSet == null) {
                CustomLogger.LogError(
                    true,
                    "PlayerAnimationGraph requires an Animator and AnimationSet."
                );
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

                Debug.LogError(
                    "Jumping and falling clips must be assigned."
                );
                return;
            }

            if (animationSet.mantle == null) {
                Debug.LogError("Mantle clip must be assigned.");
                return;
            }

            if (animationSet.crouchIdle == null ||
                animationSet.crouchWalk == null) {

                Debug.LogError("Crouching clips are missing.");
                return;
            }

            if (animationSet.slideStart == null ||
                animationSet.slideLoop == null ||
                animationSet.slideExit == null) {

                Debug.LogError("Sliding clips are missing.");
                return;
            }

            if (animationSet.death == null) {
                Debug.LogError("Death clip must be assigned.");
                return;
            }

            _deathDuration = animationSet.death.length;
            _slideStartDuration = animationSet.slideStart.length;
            _slideExitDuration = animationSet.slideExit.length;

            // Create the graph.
            _graph = PlayableGraph.Create("Player Animation Graph");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            // Root:
            // 0 = Locomotion
            // 1 = Airborne
            // 2 = Mantle
            // 3 = Crouching / Sliding
            // 4 = Death
            // 5 = Attack

            _rootMixer = AnimationMixerPlayable.Create(_graph, 6);

            // Locomotion:
            // 0 = Idle
            // 1 = Walk
            // 2 = Run

            _locomotionMixer = AnimationMixerPlayable.Create(_graph, 3);

            // Airborne:
            // 0 = Jumping
            // 1 = Falling

            _airborneMixer = AnimationMixerPlayable.Create(_graph, 2);

            // Grounded low-profile:
            // 0 = Crouch Idle
            // 1 = Crouch Walk
            // 2 = Slide Start
            // 3 = Slide Loop
            // 4 = Slide Exit

            _groundedLowMixer = AnimationMixerPlayable.Create(_graph, 5);

            // Locomotion clips.
            ConnectClip(idleClip, _locomotionMixer, 0);
            ConnectClip(animationSet.walkForward, _locomotionMixer, 1);
            ConnectClip(animationSet.runForward, _locomotionMixer, 2);

            // Airborne clips.
            _jumpPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.jumping
            );

            _fallPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.falling
            );

            _graph.Connect(_jumpPlayable, 0, _airborneMixer, 0);
            _graph.Connect(_fallPlayable, 0, _airborneMixer, 1);

            _airborneMixer.SetInputWeight(0, 1f);
            _airborneMixer.SetInputWeight(1, 0f);

            // Mantle.
            _mantlePlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.mantle
            );

            _mantlePlayable.SetTime(0);
            _mantlePlayable.SetDone(false);

            // Crouching.
            _crouchIdlePlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.crouchIdle
            );

            _crouchWalkPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.crouchWalk
            );

            _graph.Connect(_crouchIdlePlayable, 0, _groundedLowMixer, 0);
            _graph.Connect(_crouchWalkPlayable, 0, _groundedLowMixer, 1);

            // Sliding.
            _slideStartPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.slideStart
            );

            _slideLoopPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.slideLoop
            );

            _slideExitPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.slideExit
            );

            _graph.Connect(_slideStartPlayable, 0, _groundedLowMixer, 2);
            _graph.Connect(_slideLoopPlayable, 0, _groundedLowMixer, 3);
            _graph.Connect(_slideExitPlayable, 0, _groundedLowMixer, 4);

            // Death.
            _deathPlayable = AnimationClipPlayable.Create(
                _graph,
                animationSet.death
            );

            _deathPlayable.SetTime(0);
            _deathPlayable.SetDone(false);

            // Attack.
            if (animationSet.attack != null) {
                _attackDuration = animationSet.attack.length;

                _attackPlayable = AnimationClipPlayable.Create(
                    _graph,
                    animationSet.attack
                );
                
                _attackImpactNormalizedTime = Mathf.Clamp01(
                    animationSet.attackImpactTime
                );

                _attackImpactTime =
                    _attackDuration * _attackImpactNormalizedTime;

                _attackPlayable.SetTime(0);
                _attackPlayable.SetSpeed(0f);
                _attackPlayable.SetDone(false);
            }
            else {
                Debug.LogWarning(
                    "PlayerAnimationGraph: No attack animation assigned."
                );
            }

            SetGroundedLowWeights(1f, 0f, 0f, 0f, 0f);

            // Connect branches to root.
            _graph.Connect(_locomotionMixer, 0, _rootMixer, 0);
            _graph.Connect(_airborneMixer, 0, _rootMixer, 1);
            _graph.Connect(_mantlePlayable, 0, _rootMixer, 2);
            _graph.Connect(_groundedLowMixer, 0, _rootMixer, 3);
            _graph.Connect(_deathPlayable, 0, _rootMixer, 4);

            if (_attackPlayable.IsValid()) {
                _graph.Connect(_attackPlayable, 0, _rootMixer, 5);
            }

            // Initial branch weights.
            _deathWeight = 0f;
            _deathStartWeight = 0f;
            _deathTargetWeight = 0f;

            _isDeathPlaying = false;
            _isAttackPlaying = false;

            _branchWeights = LocomotionBranch;
            _transitionStartWeights = LocomotionBranch;
            _targetBranchWeights = LocomotionBranch;

            _branchBlendProgress = 1f;

            ApplyBranchWeights();

            // Create animation output.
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

        #endregion

        #region Update

        public void Update(float deltaTime) {
            if (!IsValid)
                return;

            UpdateSlideSequence();
            UpdateAttackSequence();

            if (_branchBlendProgress < 1f) {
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

                _deathWeight = Mathf.Lerp(
                    _deathStartWeight,
                    _deathTargetWeight,
                    _branchBlendProgress
                );

                ApplyBranchWeights();
            }

            // Hold the final death pose.
            if (_isDeathPlaying &&
                _deathPlayable.GetTime() >= _deathDuration) {

                _deathPlayable.SetTime(_deathDuration);
                _deathPlayable.SetSpeed(0f);

                _isDeathPlaying = false;
            }
        }

        private void UpdateAttackSequence() {
            if (!_isAttackPlaying ||
                !_attackPlayable.IsValid())
                return;

            float attackTime = (float)_attackPlayable.GetTime();

            // Fire the impact once at the configured point in the animation.
            if (!_attackImpactFired &&
                attackTime >= _attackImpactTime) {

                _attackImpactFired = true;
                AttackImpact?.Invoke();
            }

            // Finish the attack animation.
            if (attackTime < _attackDuration)
                return;

            _attackPlayable.SetTime(0);
            _attackPlayable.SetSpeed(1f);
            _attackPlayable.SetDone(false);

            _attackImpactFired = false;
            _isAttackPlaying = true;

            ApplyBranchWeights();
        }

        #endregion

        #region Attack API

        public bool TryPlayAttack() {
            if (!IsValid ||
                !_attackPlayable.IsValid() ||
                _isAttackPlaying ||
                _isDeathPlaying ||
                _deathWeight >= 0.99f)
                return false;

            _attackPlayable.SetTime(0);
            _attackPlayable.SetSpeed(1f);
            _attackPlayable.SetDone(false);

            _isAttackPlaying = true;

            // Give the attack full-body priority.
            ApplyBranchWeights();

            return true;
        }

        #endregion

        #region Movement Animation API

        public void PlayJumping() {
            if (!IsValid)
                return;

            CancelSlideSequence();

            _jumpPlayable.SetTime(0);

            _airborneMixer.SetInputWeight(0, 1f);
            _airborneMixer.SetInputWeight(1, 0f);

            TransitionToBranch(AirborneBranch);
        }

        public void PlayFalling() {
            if (!IsValid)
                return;

            CancelSlideSequence();

            _fallPlayable.SetTime(0);

            _airborneMixer.SetInputWeight(0, 0f);
            _airborneMixer.SetInputWeight(1, 1f);

            TransitionToBranch(AirborneBranch);
        }

        public void PlayMantle() {
            if (!IsValid)
                return;

            CancelSlideSequence();

            _mantlePlayable.SetTime(0);
            _mantlePlayable.SetDone(false);

            TransitionToBranch(MantleBranch);
        }

        public void PlayCrouching() {
            if (!IsValid)
                return;

            CancelSlideSequence();

            _crouchIdlePlayable.SetTime(0);
            _crouchWalkPlayable.SetTime(0);

            TransitionToBranch(CrouchBranch);
        }

        public void PlaySliding() {
            if (!IsValid)
                return;

            _isSlideActive = true;
            _isSlideStarting = true;
            _isSlideExiting = false;

            _slideStartPlayable.SetTime(0);
            _slideStartPlayable.SetDone(false);

            SetGroundedLowWeights(0f, 0f, 1f, 0f, 0f);

            TransitionToBranch(CrouchBranch);
        }

        public void PlaySlideExit(bool returnToCrouching) {
            if (!IsValid)
                return;

            _isSlideStarting = false;
            _isSlideExiting = true;
            _slideExitToCrouching = returnToCrouching;

            _slideExitPlayable.SetTime(0);
            _slideExitPlayable.SetDone(false);

            SetGroundedLowWeights(0f, 0f, 0f, 0f, 1f);

            TransitionToBranch(CrouchBranch);
        }

        public void PlayLocomotion() {
            if (!IsValid)
                return;

            CancelSlideSequence();

            TransitionToBranch(LocomotionBranch);
        }

        public void PlayDeath() {
            if (!IsValid)
                return;

            // Death interrupts an active attack.
            _isAttackPlaying = false;

            if (_attackPlayable.IsValid()) {
                _attackPlayable.SetSpeed(0f);
                _rootMixer.SetInputWeight(5, 0f);
            }

            CancelSlideSequence();

            _deathPlayable.SetTime(0);
            _deathPlayable.SetSpeed(1f);
            _deathPlayable.SetDone(false);

            _transitionStartWeights = _branchWeights;
            _targetBranchWeights = Vector4.zero;

            _deathStartWeight = _deathWeight;
            _deathTargetWeight = 1f;

            _branchBlendProgress = 0f;

            _isDeathPlaying = true;
        }

        #endregion

        #region Locomotion Blend Updates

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
                float blend = Mathf.InverseLerp(
                    0f,
                    walkSpeed,
                    speed
                );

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
            if (!IsValid || _isSlideActive)
                return;

            crouchSpeed = Mathf.Max(crouchSpeed, 0.01f);

            float speed = Mathf.Max(0f, horizontalSpeed);

            float walkWeight = Mathf.InverseLerp(
                0f,
                crouchSpeed,
                speed
            );

            float idleWeight = 1f - walkWeight;

            SetGroundedLowWeights(
                idleWeight,
                walkWeight,
                0f,
                0f,
                0f
            );
        }

        #endregion

        #region Disposal

        public void Dispose() {
            if (_graph.IsValid())
                _graph.Destroy();

            _rootMixer = default;
            _locomotionMixer = default;
            _airborneMixer = default;
            _groundedLowMixer = default;

            _jumpPlayable = default;
            _fallPlayable = default;
            _mantlePlayable = default;

            _crouchIdlePlayable = default;
            _crouchWalkPlayable = default;

            _slideStartPlayable = default;
            _slideLoopPlayable = default;
            _slideExitPlayable = default;

            _deathPlayable = default;
            _attackPlayable = default;

            _deathDuration = 0f;
            _deathWeight = 0f;
            _deathStartWeight = 0f;
            _deathTargetWeight = 0f;

            _slideStartDuration = 0f;
            _slideExitDuration = 0f;

            _attackDuration = 0f;

            _isDeathPlaying = false;
            _isAttackPlaying = false;

            _isSlideActive = false;
            _isSlideStarting = false;
            _isSlideExiting = false;
            _slideExitToCrouching = false;

            _branchWeights = Vector4.zero;
            _transitionStartWeights = Vector4.zero;
            _targetBranchWeights = Vector4.zero;

            _branchBlendProgress = 0f;
            
            _attackImpactTime = 0f;
            _attackImpactNormalizedTime = 0f;
            _attackImpactFired = false;

            AttackImpact = null;
        }

        #endregion

        #region Private Helpers

        private void UpdateSlideSequence() {
            // Once the start animation finishes, switch to the looping slide.
            if (_isSlideStarting &&
                _slideStartPlayable.GetTime() >= _slideStartDuration) {

                _isSlideStarting = false;

                SetGroundedLowWeights(
                    0f,
                    0f,
                    0f,
                    1f,
                    0f
                );
            }

            // Once the exit animation finishes, return to the appropriate branch.
            if (_isSlideExiting &&
                _slideExitPlayable.GetTime() >= _slideExitDuration - 0.01f) {

                _isSlideExiting = false;
                _isSlideActive = false;

                if (_slideExitToCrouching) {
                    SetGroundedLowWeights(
                        1f,
                        0f,
                        0f,
                        0f,
                        0f
                    );

                    TransitionToBranch(CrouchBranch);
                }
                else {
                    TransitionToBranch(LocomotionBranch);
                }
            }
        }

        private void CancelSlideSequence() {
            _isSlideActive = false;
            _isSlideStarting = false;
            _isSlideExiting = false;

            SetGroundedLowWeights(
                1f,
                0f,
                0f,
                0f,
                0f
            );
        }

        private void SetGroundedLowWeights(
            float crouchIdle,
            float crouchWalk,
            float slideStart,
            float slideLoop,
            float slideExit
        ) {
            _groundedLowMixer.SetInputWeight(0, crouchIdle);
            _groundedLowMixer.SetInputWeight(1, crouchWalk);
            _groundedLowMixer.SetInputWeight(2, slideStart);
            _groundedLowMixer.SetInputWeight(3, slideLoop);
            _groundedLowMixer.SetInputWeight(4, slideExit);
        }

        private void TransitionToBranch(Vector4 targetWeights) {
            if (_targetBranchWeights == targetWeights)
                return;

            _transitionStartWeights = _branchWeights;
            _targetBranchWeights = targetWeights;

            _branchBlendProgress = 0f;
        }

        private void ApplyBranchWeights() {
            if (_isAttackPlaying) {
                // Attack overrides the other full-body branches.
                for (int i = 0; i < 5; i++)
                    _rootMixer.SetInputWeight(i, 0f);

                _rootMixer.SetInputWeight(5, 1f);
                return;
            }

            _rootMixer.SetInputWeight(0, _branchWeights.x);
            _rootMixer.SetInputWeight(1, _branchWeights.y);
            _rootMixer.SetInputWeight(2, _branchWeights.z);
            _rootMixer.SetInputWeight(3, _branchWeights.w);
            _rootMixer.SetInputWeight(4, _deathWeight);
            _rootMixer.SetInputWeight(5, 0f);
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
