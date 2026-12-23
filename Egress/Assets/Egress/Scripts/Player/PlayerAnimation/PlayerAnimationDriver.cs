
using Blackbox.Core.Logger;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;
using Egress.Scripts.Player.States;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimationDriver : MonoBehaviour {
        #region Inspector Fields

        [Header("Animation Settings")]
        [SerializeField, Min(0f)] private float crossFadeDuration = 0.15f;

        [Header("Combat")]
        [SerializeField, Min(0.1f)] private float closeAttackRange = 1.5f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        #region Animator Hashes

        // Locomotion
        private static readonly int MoveBlendHash = Animator.StringToHash("Base Layer.MoveBlend");
        private static readonly int CrouchBlendHash = Animator.StringToHash("Base Layer.CrouchBlend");
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");

        // Airborne
        private static readonly int JumpStartHash = Animator.StringToHash("Base Layer.JumpStart");
        private static readonly int JumpLoopHash = Animator.StringToHash("Base Layer.JumpLoop");
        private static readonly int JumpLandNoMovementHardHash = Animator.StringToHash("Base Layer.JumpLandNoMovementHard");
        private static readonly int JumpLandMovingHash = Animator.StringToHash("Base Layer.JumpLandMoving");

        // Traversal
        private static readonly int MantleHash = Animator.StringToHash("Base Layer.ClimbUp1m");

        // Sliding
        private static readonly int SlideStartHash = Animator.StringToHash("Base Layer.SlideStart");
        private static readonly int SlideLoopHash = Animator.StringToHash("Base Layer.SlideLoop");
        private static readonly int SlideExitHash = Animator.StringToHash("Base Layer.SlideExit");

        // Stopping
        private static readonly int RunToStopHash = Animator.StringToHash("Base Layer.RunToStop");

        // Close-range combat
        private static readonly int PunchJabHash = Animator.StringToHash("Base Layer.PunchJab");
        private static readonly int PunchHookHash = Animator.StringToHash("Base Layer.PunchHook");
        private static readonly int PunchCrossHash = Animator.StringToHash("Base Layer.PunchCross");

        // Distant combat
        private static readonly int FlyingKneePunchHash = Animator.StringToHash("Base Layer.FlyingKneePunch");
        private static readonly int DropKickHash = Animator.StringToHash("Base Layer.DropKick");
        private static readonly int InvertedDoubleKickToUpHash = Animator.StringToHash("Base Layer.InvertedDoubleKickToUp");

        // Death
        private static readonly int DeathHash = Animator.StringToHash("Base Layer.DeathLayback");

        // Attack rotation
        private static readonly int[] CloseAttackHashes = {
            PunchJabHash,
            PunchHookHash,
            PunchCrossHash
        };

        private static readonly int[] DistantAttackHashes = {
            FlyingKneePunchHash,
            DropKickHash,
            InvertedDoubleKickToUpHash
        };

        #endregion

        #region Private Fields

        private Animator _animator;
        private PlayerController _playerController;
        private PlayerCtx _ctx;

        private State _lastState;

        private bool _hasMoveSpeedParameter;

        private bool _isAttackPlaying;
        private bool _attackStateEntered;
        private int _activeAttackHash;

        private int _nextCloseAttackIndex;
        private int _nextDistantAttackIndex;

        private bool _isJumpStartPlaying;
        private bool _isLandingPlaying;
        private bool _isRunToStopPlaying;

        private bool _isSlideStarting;
        private bool _isSlideExiting;

        private bool _airborneHadMoveInput;

        private int _slideExitDestinationHash;

        #endregion

        #region Properties

        public bool IsAttackPlaying => _isAttackPlaying;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _animator = GetComponent<Animator>();
        }

        private void Start() {
            _playerController = GetComponentInParent<PlayerController>();

            if (_playerController == null) {
                CustomLogger.LogError(
                    showLogs,
                    "PlayerAnimationDriver requires a PlayerController in its parent hierarchy."
                );

                enabled = false;
                return;
            }

            _ctx = _playerController._ctx;

            if (_ctx == null) {
                CustomLogger.LogError(
                    showLogs,
                    "PlayerAnimationDriver could not find PlayerCtx."
                );

                enabled = false;
                return;
            }

            if (_animator.runtimeAnimatorController == null) {
                CustomLogger.LogError(
                    showLogs,
                    "PlayerAnimationDriver requires an Animator Controller."
                );

                enabled = false;
                return;
            }

            _hasMoveSpeedParameter = HasFloatParameter(MoveSpeedHash);

            if (!_hasMoveSpeedParameter) {
                CustomLogger.LogError(
                    showLogs,
                    "Animator is missing the MoveSpeed float parameter."
                );
            }
        }

        private void Update() {
            if (_ctx == null || _animator == null)
                return;

            TrackAirborneMovement();
            UpdateBlendParameters();
            UpdateStateAnimation();

            // Movement sequences must not replace an active attack.
            if (!_isAttackPlaying)
                UpdateAnimationSequences();
        }

        #endregion

        #region Combat

        public bool PlayAttack(bool hasTarget, float distance) {
            if (_animator == null || _playerController == null || _isAttackPlaying)
                return false;

            if (_playerController.CurrentState is DeadState)
                return false;

            bool useDistantAttack = hasTarget && distance > closeAttackRange;
            int attackHash = GetNextAttackHash(useDistantAttack);

            if (!CanPlayState(attackHash))
                return false;

            StopMovementSequences();

            // Use a very short transition so the attack responds immediately.
            _animator.CrossFade(attackHash, 0.05f, 0, 0f);

            _activeAttackHash = attackHash;
            _attackStateEntered = false;
            _isAttackPlaying = true;

            CustomLogger.Log(
                showLogs,
                $"Playing attack: {GetAttackAnimationName(attackHash)}"
            );

            return true;
        }

        public bool IsAttackComplete() {
            if (!_isAttackPlaying || _activeAttackHash == 0)
                return false;

            AnimatorStateInfo currentState = _animator.GetCurrentAnimatorStateInfo(0);

            // The attack is now the active Animator state.
            if (currentState.fullPathHash == _activeAttackHash) {
                _attackStateEntered = true;
                return currentState.normalizedTime >= 1f;
            }

            // The Animator may still be transitioning into the attack.
            if (_animator.IsInTransition(0)) {
                AnimatorStateInfo nextState = _animator.GetNextAnimatorStateInfo(0);

                if (nextState.fullPathHash == _activeAttackHash) {
                    _attackStateEntered = true;
                    return nextState.normalizedTime >= 1f;
                }
            }

            // The attack state has been exited after it was entered.
            return _attackStateEntered;
        }

        public void EndAttack() {
            if (!_isAttackPlaying)
                return;

            string attackName = GetAttackAnimationName(_activeAttackHash);

            _isAttackPlaying = false;
            _attackStateEntered = false;
            _activeAttackHash = 0;

            if (_playerController == null || _animator == null)
                return;

            State currentState = _playerController.CurrentState;

            if (currentState == null || currentState is DeadState)
                return;

            // If the HSM changed state during the attack, process that transition.
            // Otherwise, restore the animation for the current state.
            if (currentState != _lastState) {
                UpdateStateAnimation();
            }
            else {
                PlayAnimationForState(currentState);
            }
        }

        private int GetNextAttackHash(bool distant) {
            if (distant) {
                int hash = DistantAttackHashes[_nextDistantAttackIndex];

                _nextDistantAttackIndex =
                    (_nextDistantAttackIndex + 1) % DistantAttackHashes.Length;

                return hash;
            }

            int closeHash = CloseAttackHashes[_nextCloseAttackIndex];

            _nextCloseAttackIndex =
                (_nextCloseAttackIndex + 1) % CloseAttackHashes.Length;

            return closeHash;
        }

        private string GetAttackAnimationName(int hash) {
            if (hash == PunchJabHash) return "PunchJab";
            if (hash == PunchHookHash) return "PunchHook";
            if (hash == PunchCrossHash) return "PunchCross";
            if (hash == FlyingKneePunchHash) return "FlyingKneePunch";
            if (hash == DropKickHash) return "DropKick";
            if (hash == InvertedDoubleKickToUpHash) return "InvertedDoubleKickToUp";

            return "Unknown Attack";
        }

        #endregion

        #region Blend Parameters

        private void UpdateBlendParameters() {
            if (!_hasMoveSpeedParameter)
                return;
            
            float speed = Mathf.Max(0f, _ctx.HorizontalSpeed);
            float moveSpeed;

            if (_playerController.CurrentState is CrouchingState) {
                float crouchSpeed = Mathf.Max(0.01f, _ctx.Data.crouchSpeed);
                moveSpeed = Mathf.InverseLerp(0f, crouchSpeed, speed);
            }
            else {
                float walkSpeed = Mathf.Max(0.01f, _ctx.Data.walkSpeed);
                float sprintSpeed = Mathf.Max(walkSpeed + 0.01f, _ctx.Data.sprintSpeed);

                if (speed <= walkSpeed) {
                    moveSpeed = Mathf.InverseLerp(0f, walkSpeed, speed) * 0.5f;
                }
                else {
                    moveSpeed = 0.5f + Mathf.InverseLerp(walkSpeed, sprintSpeed, speed) * 0.5f;
                }
            }

            if (moveSpeed <= -0.1f) {
                moveSpeed = 0;
            }

            _animator.SetFloat(MoveSpeedHash, Mathf.Clamp01(moveSpeed));
        }

        private bool HasFloatParameter(int parameterHash) {
            foreach (AnimatorControllerParameter parameter in _animator.parameters) {
                if (parameter.nameHash == parameterHash &&
                    parameter.type == AnimatorControllerParameterType.Float)
                    return true;
            }

            return false;
        }

        #endregion

        #region HSM State Changes

        private void UpdateStateAnimation() {
            State currentState = _playerController.CurrentState;

            if (currentState == null || currentState == _lastState)
                return;

            State previousState = _lastState;

            // Death must always be able to interrupt an attack.
            if (currentState is DeadState) {
                _lastState = currentState;

                _isAttackPlaying = false;
                _attackStateEntered = false;
                _activeAttackHash = 0;

                StopAllAnimationSequences();
                PlayState(DeathHash);
                return;
            }

            // Preserve the previous state while attacking.
            // Once the attack ends, the transition can still be handled correctly.
            if (_isAttackPlaying)
                return;

            bool wasSliding = previousState is SlidingState;
            bool wasAirborne = IsAirborneState(previousState);
            bool wasSprinting = previousState is SprintingState;

            _lastState = currentState;

            if (currentState is MantlingState) {
                StopMovementSequences();
                PlayState(MantleHash);
                return;
            }

            if (currentState is JumpingState) {
                _airborneHadMoveInput = _ctx.HasMoveInput;

                _isLandingPlaying = false;
                _isRunToStopPlaying = false;

                _isJumpStartPlaying = PlayState(JumpStartHash);

                if (!_isJumpStartPlaying)
                    PlayState(JumpLoopHash);

                return;
            }

            if (currentState is FallingState) {
                if (!wasAirborne)
                    _airborneHadMoveInput = _ctx.HasMoveInput;

                _isLandingPlaying = false;
                _isRunToStopPlaying = false;

                if (!_isJumpStartPlaying)
                    PlayState(JumpLoopHash);

                return;
            }

            if (wasAirborne && IsGroundedMovementState(currentState)) {
                StartLanding();
                return;
            }

            if (wasSliding) {
                HandleSlideExit(currentState);
                return;
            }

            if (wasSprinting &&
                currentState is WalkingState &&
                !_ctx.HasMoveInput) {

                _isRunToStopPlaying = PlayState(RunToStopHash);

                if (!_isRunToStopPlaying)
                    PlayState(MoveBlendHash);

                return;
            }

            PlayAnimationForState(currentState);
        }

        private bool IsAirborneState(State state) {
            return state is JumpingState || state is FallingState;
        }

        private bool IsGroundedMovementState(State state) {
            return state is WalkingState ||
                   state is SprintingState ||
                   state is CrouchingState ||
                   state is SlidingState;
        }

        private void PlayAnimationForState(State state) {
            if (state == null)
                return;

            if (state is MantlingState) {
                PlayState(MantleHash);
            }
            else if (state is JumpingState || state is FallingState) {
                PlayState(JumpLoopHash);
            }
            else if (state is SlidingState) {
                _isSlideStarting = true;
                _isSlideExiting = false;

                PlayState(SlideStartHash);
            }
            else if (state is CrouchingState) {
                PlayState(CrouchBlendHash);
            }
            else if (state is WalkingState || state is SprintingState) {
                PlayState(MoveBlendHash);
            }
        }

        #endregion

        #region Airborne and Landing

        private void TrackAirborneMovement() {
            State currentState = _playerController.CurrentState;

            if (!IsAirborneState(currentState))
                return;

            if (_ctx.HasMoveInput)
                _airborneHadMoveInput = true;
        }

        private void StartLanding() {
            _isJumpStartPlaying = false;
            _isRunToStopPlaying = false;

            bool isMoving = _airborneHadMoveInput || _ctx.HasMoveInput;

            int landingHash = isMoving
                ? JumpLandMovingHash
                : JumpLandNoMovementHardHash;

            _airborneHadMoveInput = false;

            _isLandingPlaying = PlayState(landingHash);

            if (!_isLandingPlaying)
                PlayAnimationForState(_playerController.CurrentState);
        }

        private void UpdateJumpStart() {
            if (!_isJumpStartPlaying || !IsCurrentState(JumpStartHash))
                return;

            AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isJumpStartPlaying = false;

            State currentState = _playerController.CurrentState;

            if (IsAirborneState(currentState))
                PlayState(JumpLoopHash);
        }

        private void UpdateLanding() {
            if (!_isLandingPlaying ||
                (!IsCurrentState(JumpLandMovingHash) &&
                 !IsCurrentState(JumpLandNoMovementHardHash)))
                return;

            AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isLandingPlaying = false;
            PlayAnimationForState(_playerController.CurrentState);
        }

        #endregion

        #region Sliding

        private void HandleSlideExit(State currentState) {
            _isSlideStarting = false;

            if (currentState is MantlingState) {
                _isSlideExiting = false;
                PlayState(MantleHash);
                return;
            }

            if (currentState is CrouchingState) {
                _slideExitDestinationHash = CrouchBlendHash;
            }
            else if (currentState is WalkingState || currentState is SprintingState) {
                _slideExitDestinationHash = MoveBlendHash;
            }
            else {
                _isSlideExiting = false;
                PlayAnimationForState(currentState);
                return;
            }

            _isSlideExiting = true;
            PlayState(SlideExitHash);
        }

        private void UpdateSlideSequence() {
            if (_isSlideStarting) {
                if (!IsCurrentState(SlideStartHash))
                    return;

                AnimatorStateInfo startInfo = _animator.GetCurrentAnimatorStateInfo(0);

                if (startInfo.normalizedTime >= 1f) {
                    _isSlideStarting = false;
                    PlayState(SlideLoopHash);
                }

                return;
            }

            if (_isSlideExiting) {
                if (!IsCurrentState(SlideExitHash))
                    return;

                AnimatorStateInfo exitInfo = _animator.GetCurrentAnimatorStateInfo(0);

                if (exitInfo.normalizedTime >= 1f) {
                    _isSlideExiting = false;
                    PlayState(_slideExitDestinationHash);
                }
            }
        }

        #endregion

        #region Run To Stop

        private void UpdateRunToStop() {
            if (!_isRunToStopPlaying)
                return;

            if (_ctx.HasMoveInput) {
                _isRunToStopPlaying = false;
                PlayState(MoveBlendHash);
                return;
            }

            if (!IsCurrentState(RunToStopHash))
                return;

            AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isRunToStopPlaying = false;
            PlayState(MoveBlendHash);
        }

        #endregion

        #region Sequence Updates

        private void UpdateAnimationSequences() {
            UpdateJumpStart();
            UpdateLanding();
            UpdateSlideSequence();
            UpdateRunToStop();
        }

        private void StopMovementSequences() {
            _isJumpStartPlaying = false;
            _isLandingPlaying = false;
            _isRunToStopPlaying = false;
            _isSlideStarting = false;
            _isSlideExiting = false;
        }

        private void StopAllAnimationSequences() {
            StopMovementSequences();
        }

        #endregion

        #region Animator Helpers

        private bool IsCurrentState(int stateHash) {
            AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);

            if (current.fullPathHash == stateHash)
                return true;

            if (_animator.IsInTransition(0)) {
                AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(0);
                return next.fullPathHash == stateHash;
            }

            return false;
        }

        private bool CanPlayState(int stateHash) {
            if (_animator.HasState(0, stateHash))
                return true;

            CustomLogger.LogWarning(
                showLogs,
                $"Animator state hash {stateHash} was not found in layer 0."
            );

            return false;
        }

        private bool PlayState(int stateHash) {
            if (!CanPlayState(stateHash))
                return false;

            _animator.CrossFade(stateHash, crossFadeDuration, 0, 0f);
            return true;
        }

        #endregion
    }
}
