
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using Egress.Scripts.Player.States;
using UnityEngine;

namespace Egress.Scripts.Player.PlayerAnimation {
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimationDriver : MonoBehaviour {
        #region Inspector Fields

        [Header("Animation Settings")]
        [SerializeField, Min(0f)]
        private float crossFadeDuration = 0.15f;
        
        [Header("Falling Animation")]
        [SerializeField, Min(0.1f)]
        private float minFallAnimationSpeed = 0.85f;

        [SerializeField, Min(0.1f)]
        private float maxFallAnimationSpeed = 1.25f;

        [SerializeField, Min(0.1f)]
        private float fallSpeedForMaxAnimationSpeed = 18f;

        [SerializeField, Min(0f)]
        private float fallSpeedDampTime = 0.12f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        #region Animator Hashes

        // Locomotion
        private static readonly int MoveBlendHash =
            Animator.StringToHash("Base Layer.MoveBlend");

        private static readonly int CrouchBlendHash =
            Animator.StringToHash("Base Layer.CrouchBlend");

        // Airborne
        private static readonly int JumpStartHash =
            Animator.StringToHash("Base Layer.JumpStart");

        private static readonly int JumpLoopHash =
            Animator.StringToHash("Base Layer.JumpLoop");

        private static readonly int JumpLandNoMovementHardHash =
            Animator.StringToHash("Base Layer.JumpLandNoMovementHard");

        private static readonly int JumpLandMovingHash =
            Animator.StringToHash("Base Layer.JumpLandMoving");

        // Traversal
        private static readonly int MantleHash =
            Animator.StringToHash("Base Layer.ClimbUp1m");

        // Sliding
        private static readonly int SlideStartHash =
            Animator.StringToHash("Base Layer.SlideStart");

        private static readonly int SlideLoopHash =
            Animator.StringToHash("Base Layer.SlideLoop");

        private static readonly int SlideExitHash =
            Animator.StringToHash("Base Layer.SlideExit");

        // Stopping
        private static readonly int RunToStopHash =
            Animator.StringToHash("Base Layer.RunToStop");

        // Combat and death
        private static readonly int AttackHash =
            Animator.StringToHash("Base Layer.PunchJab");

        private static readonly int DeathHash =
            Animator.StringToHash("Base Layer.DeathLayback");

        // Blend tree parameters
        private static readonly int MoveSpeedHash =
            Animator.StringToHash("MoveSpeed");
        
        private static readonly int FallSpeedHash =
            Animator.StringToHash("FallSpeed");

        #endregion

        #region Private Fields

        private Animator _animator;
        private PlayerController _playerController;
        private PlayerCtx _ctx;

        private State _lastState;

        private ICombatTarget _pendingAttackTarget;
        private EventBinding<CombatAttackAcceptedEvent> _attackAcceptedBinding;

        private bool _hasMoveSpeedParameter;

        private bool _isAttackPlaying;
        private bool _attackImpactRaised;
        private bool _hasFallSpeedParameter;

        private bool _isJumpStartPlaying;
        private bool _isLandingPlaying;
        private bool _isRunToStopPlaying;

        private bool _isSlideStarting;
        private bool _isSlideExiting;

        // Remembers whether movement input occurred at any point
        // during the current airborne sequence.
        private bool _airborneHadMoveInput;

        private int _slideExitDestinationHash;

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
                Debug.LogError(
                    "PlayerAnimationDriver: Animator is missing the MoveSpeed float parameter.",
                    this
                );
            }

            BindCombatEvents();
        }

        private void Update() {
            if (_ctx == null || _animator == null)
                return;

            TrackAirborneMovement();

            UpdateBlendParameters();
            UpdateStateAnimation();
            UpdateAnimationSequences();
        }

        private void OnDestroy() {
            UnbindCombatEvents();
        }

        #endregion

        #region Combat Events

        private void BindCombatEvents() {
            _attackAcceptedBinding =
                new EventBinding<CombatAttackAcceptedEvent>(
                    HandleAttackAccepted
                );

            EventBus<CombatAttackAcceptedEvent>.AddBinding(
                _attackAcceptedBinding
            );
        }

        private void UnbindCombatEvents() {
            if (_attackAcceptedBinding == null)
                return;

            EventBus<CombatAttackAcceptedEvent>.RemoveBinding(
                _attackAcceptedBinding
            );

            _attackAcceptedBinding = null;
        }

        private void HandleAttackAccepted(
            CombatAttackAcceptedEvent combatEvent
        ) {
            if (_playerController == null ||
                combatEvent.Attacker != _playerController.transform)
                return;

            if (_isAttackPlaying ||
                _playerController.CurrentState is DeadState)
                return;

            if (!CanPlayState(AttackHash))
                return;

            _pendingAttackTarget = combatEvent.Target;
            _attackImpactRaised = false;
            _isAttackPlaying = true;

            StopMovementSequences();
            PlayState(AttackHash);
        }

        /// <summary>
        /// Called by Blackbox AnimationEventReceiver
        /// when the attack impact event is reached.
        /// </summary>
        public void OnAttackImpactAnimationEvent() {
            if (!_isAttackPlaying || _attackImpactRaised)
                return;

            _attackImpactRaised = true;

            EventBus<CombatAttackImpactEvent>.Raise(
                new CombatAttackImpactEvent(
                    _playerController.transform,
                    _pendingAttackTarget
                )
            );
        }

        #endregion

        #region Blend Parameters

        private void UpdateBlendParameters() {
            if (!_hasMoveSpeedParameter)
                return;

            float speed = Mathf.Max(0f, _ctx.HorizontalSpeed);
            float moveSpeed;

            if (_playerController.CurrentState is CrouchingState) {
                float crouchSpeed = Mathf.Max(
                    0.01f,
                    _ctx.Data.crouchSpeed
                );

                moveSpeed = Mathf.InverseLerp(
                    0f,
                    crouchSpeed,
                    speed
                );
            }
            else {
                float walkSpeed = Mathf.Max(
                    0.01f,
                    _ctx.Data.walkSpeed
                );

                float sprintSpeed = Mathf.Max(
                    walkSpeed + 0.01f,
                    _ctx.Data.sprintSpeed
                );

                if (speed <= walkSpeed) {
                    moveSpeed = Mathf.InverseLerp(
                        0f,
                        walkSpeed,
                        speed
                    ) * 0.5f;
                }
                else {
                    moveSpeed = 0.5f + (
                        Mathf.InverseLerp(
                            walkSpeed,
                            sprintSpeed,
                            speed
                        ) * 0.5f
                    );
                }
            }

            _animator.SetFloat(
                MoveSpeedHash,
                Mathf.Clamp01(moveSpeed)
            );
        }

        private bool HasFloatParameter(int parameterHash) {
            foreach (AnimatorControllerParameter parameter
                     in _animator.parameters) {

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

            bool wasSliding = previousState is SlidingState;
            bool wasAirborne =
                previousState is JumpingState ||
                previousState is FallingState;

            bool wasSprinting = previousState is SprintingState;

            _lastState = currentState;

            // Death interrupts everything.
            if (currentState is DeadState) {
                StopAllAnimationSequences();
                PlayState(DeathHash);
                return;
            }

            // Do not interrupt an attack for ordinary movement changes.
            if (_isAttackPlaying)
                return;

            // Mantling takes priority over landing.
            if (currentState is MantlingState) {
                StopMovementSequences();
                PlayState(MantleHash);
                return;
            }

            // Starting a new jump, including a coyote jump from falling.
            if (currentState is JumpingState) {
                _airborneHadMoveInput = _ctx.HasMoveInput;

                _isLandingPlaying = false;
                _isRunToStopPlaying = false;

                _isJumpStartPlaying = PlayState(JumpStartHash);

                if (!_isJumpStartPlaying)
                    PlayState(JumpLoopHash);

                return;
            }

            // Entering a fall from grounded movement.
            if (currentState is FallingState) {
                if (!wasAirborne)
                    _airborneHadMoveInput = _ctx.HasMoveInput;

                _isLandingPlaying = false;
                _isRunToStopPlaying = false;

                // If JumpStart is still playing, let it finish first.
                if (!_isJumpStartPlaying)
                    PlayState(JumpLoopHash);

                return;
            }

            // Landing after jumping or falling.
            if (wasAirborne && IsGroundedMovementState(currentState)) {
                StartLanding();
                return;
            }

            // Handle transitions out of SlidingState.
            if (wasSliding) {
                HandleSlideExit(currentState);
                return;
            }

            // Sprinting directly into no movement.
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

        private bool IsGroundedMovementState(State state) {
            return state is WalkingState ||
                   state is SprintingState ||
                   state is CrouchingState ||
                   state is SlidingState;
        }

        private void PlayAnimationForState(State state) {
            if (state is MantlingState) {
                PlayState(MantleHash);
            }
            else if (state is JumpingState ||
                     state is FallingState) {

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
            else if (state is WalkingState ||
                     state is SprintingState) {

                PlayState(MoveBlendHash);
            }
        }

        #endregion

        #region Airborne and Landing

        private void TrackAirborneMovement() {
            State currentState = _playerController.CurrentState;

            if (!(currentState is JumpingState) &&
                !(currentState is FallingState))
                return;

            if (_ctx.HasMoveInput)
                _airborneHadMoveInput = true;
        }

        private void StartLanding() {
            _isJumpStartPlaying = false;
            _isRunToStopPlaying = false;

            bool isMoving =
                _airborneHadMoveInput ||
                _ctx.HasMoveInput;

            int landingHash = isMoving
                ? JumpLandMovingHash
                : JumpLandNoMovementHardHash;

            _airborneHadMoveInput = false;

            _isLandingPlaying = PlayState(landingHash);

            // Fall back to locomotion if the selected landing
            // state has not yet been added to the Animator.
            if (!_isLandingPlaying)
                PlayAnimationForState(_playerController.CurrentState);
        }

        private void UpdateJumpStart() {
            if (!_isJumpStartPlaying ||
                !IsCurrentState(JumpStartHash))
                return;

            AnimatorStateInfo stateInfo =
                _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isJumpStartPlaying = false;

            // The HSM may already have moved from Jumping to Falling.
            // Both states belong to the same airborne sequence.
            State currentState = _playerController.CurrentState;

            if (currentState is JumpingState ||
                currentState is FallingState) {

                PlayState(JumpLoopHash);
            }
        }

        private void UpdateLanding() {
            if (!_isLandingPlaying ||
                !IsCurrentState(JumpLandMovingHash) &&
                !IsCurrentState(JumpLandNoMovementHardHash))
                return;

            AnimatorStateInfo stateInfo =
                _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isLandingPlaying = false;

            PlayAnimationForState(
                _playerController.CurrentState
            );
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
            else if (currentState is WalkingState ||
                     currentState is SprintingState) {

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

                AnimatorStateInfo startInfo =
                    _animator.GetCurrentAnimatorStateInfo(0);

                if (startInfo.normalizedTime >= 1f) {
                    _isSlideStarting = false;
                    PlayState(SlideLoopHash);
                }

                return;
            }

            if (_isSlideExiting) {
                if (!IsCurrentState(SlideExitHash))
                    return;

                AnimatorStateInfo exitInfo =
                    _animator.GetCurrentAnimatorStateInfo(0);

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

            // Allow movement to interrupt the stopping animation.
            if (_ctx.HasMoveInput) {
                _isRunToStopPlaying = false;
                PlayState(MoveBlendHash);
                return;
            }

            if (!IsCurrentState(RunToStopHash))
                return;

            AnimatorStateInfo stateInfo =
                _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isRunToStopPlaying = false;
            PlayState(MoveBlendHash);
        }

        #endregion

        #region Attack

        private void UpdateAttack() {
            if (!_isAttackPlaying ||
                !IsCurrentState(AttackHash))
                return;

            AnimatorStateInfo stateInfo =
                _animator.GetCurrentAnimatorStateInfo(0);

            if (stateInfo.normalizedTime < 1f)
                return;

            _isAttackPlaying = false;
            _attackImpactRaised = false;
            _pendingAttackTarget = null;

            // Restore the animation for the current gameplay state.
            PlayAnimationForState(
                _playerController.CurrentState
            );
        }

        #endregion

        #region Sequence Updates

        private void UpdateAnimationSequences() {
            UpdateJumpStart();
            UpdateLanding();
            UpdateSlideSequence();
            UpdateRunToStop();
            UpdateAttack();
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

            _isAttackPlaying = false;
            _attackImpactRaised = false;
            _pendingAttackTarget = null;
        }

        #endregion

        #region Animator Helpers

        private bool IsCurrentState(int stateHash) {
            AnimatorStateInfo current =
                _animator.GetCurrentAnimatorStateInfo(0);

            if (current.fullPathHash == stateHash)
                return true;

            if (_animator.IsInTransition(0)) {
                AnimatorStateInfo next =
                    _animator.GetNextAnimatorStateInfo(0);

                return next.fullPathHash == stateHash;
            }

            return false;
        }

        private bool CanPlayState(int stateHash) {
            if (_animator.HasState(0, stateHash))
                return true;

            Debug.LogWarning(
                $"PlayerAnimationDriver: Animator state hash {stateHash} " +
                "was not found in layer 0.",
                this
            );

            return false;
        }

        private bool PlayState(int stateHash) {
            if (!CanPlayState(stateHash))
                return false;

            _animator.CrossFade(
                stateHash,
                crossFadeDuration,
                0
            );

            return true;
        }

        #endregion
    }
}
