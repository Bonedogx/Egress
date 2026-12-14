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
        [Header("Animation References")]
        [SerializeField] private PlayerAnimationSet animationSet;

        [Header("Debug Settings")]
        [SerializeField] private bool showLogs = true;
        #endregion

        #region Private Fields
        private Animator _animator;
        private PlayerController _playerController;
        private PlayerCtx _ctx;

        private PlayerAnimationGraph _animationGraph;

        private State _lastState;
        
        private ICombatTarget _pendingAttackTarget;

        private EventBinding<CombatAttackAcceptedEvent> _attackAcceptedBinding;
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

            if (animationSet == null) {
                CustomLogger.LogError(
                    showLogs,
                    "PlayerAnimationDriver requires a PlayerAnimationSet."
                );

                enabled = false;
                return;
            }

            _animationGraph = new PlayerAnimationGraph();
            _animationGraph.Initialize(_animator, animationSet);

            if (!_animationGraph.IsValid) {
                enabled = false;
                return;
            }

            BindCombatEvents();
        }

        private void Update() {
            if (_ctx == null || _animationGraph == null)
                return;

            UpdateLocomotion();
            UpdateStateAnimation();

            _animationGraph.Update(Time.deltaTime);
        }

        private void OnDestroy() {
            UnbindCombatEvents();

            if (_animationGraph != null) {
                _animationGraph.AttackImpact -= HandleAttackImpact;
                _animationGraph.Dispose();
            }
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
            
            _animationGraph.AttackImpact += HandleAttackImpact;
        }

        private void UnbindCombatEvents() {
            if (_attackAcceptedBinding == null)
                return;

            EventBus<CombatAttackAcceptedEvent>.RemoveBinding(
                _attackAcceptedBinding
            );

            _attackAcceptedBinding = null;
        }

        private void HandleAttackAccepted(CombatAttackAcceptedEvent combatEvent) {
            if (_playerController == null ||
                combatEvent.Attacker != _playerController.transform)
                return;
            
            if (_animationGraph.IsAttackPlaying)
                return;

            // Capture the target selected when the attack was accepted.
            _pendingAttackTarget = combatEvent.Target;

            if (_animationGraph.TryPlayAttack())
                return;

            _pendingAttackTarget = null;

            if (showLogs) {
                Debug.LogWarning(
                    "PlayerAnimationDriver: Attack animation could not start. " +
                    "Check the assigned attack clip or whether another attack is playing.",
                    this
                );
            }
        }
        
        private void HandleAttackImpact() {
            if (_playerController == null)
                return;

            EventBus<CombatAttackImpactEvent>.Raise(
                new CombatAttackImpactEvent(
                    _playerController.transform,
                    _pendingAttackTarget
                )
            );

            // Clear the captured target after this attack's impact.
            _pendingAttackTarget = null;
        }
        #endregion

        #region Private API
        private void UpdateLocomotion() {
            if (_ctx == null || _animationGraph == null)
                return;

            _animationGraph.UpdateLocomotion(
                _ctx.HorizontalSpeed,
                _ctx.Data.walkSpeed,
                _ctx.Data.sprintSpeed
            );

            _animationGraph.UpdateCrouching(
                _ctx.HorizontalSpeed,
                _ctx.Data.crouchSpeed
            );
        }

        private void UpdateStateAnimation() {
            State currentState = _playerController.CurrentState;

            if (currentState == null || currentState == _lastState)
                return;

            bool wasSliding = _lastState is SlidingState;

            _lastState = currentState;

            if (currentState is DeadState) {
                _animationGraph.PlayDeath();
                return;
            }

            // Handle transitions out of SlidingState.
            if (wasSliding) {
                if (currentState is MantlingState) {
                    _animationGraph.PlayMantle();
                }
                else if (currentState is CrouchingState) {
                    _animationGraph.PlaySlideExit(true);
                }
                else if (currentState is WalkingState ||
                         currentState is SprintingState) {
                    _animationGraph.PlaySlideExit(false);
                }

                return;
            }

            // Handle normal state entries.
            if (currentState is MantlingState) {
                _animationGraph.PlayMantle();
            }
            else if (currentState is JumpingState) {
                _animationGraph.PlayJumping();
            }
            else if (currentState is FallingState) {
                _animationGraph.PlayFalling();
            }
            else if (currentState is SlidingState) {
                _animationGraph.PlaySliding();
            }
            else if (currentState is CrouchingState) {
                _animationGraph.PlayCrouching();
            }
            else if (currentState is WalkingState ||
                     currentState is SprintingState) {
                _animationGraph.PlayLocomotion();
            }
        }
        #endregion
    }
}