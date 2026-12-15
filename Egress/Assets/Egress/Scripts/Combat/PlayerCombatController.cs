
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using Egress.Scripts.Player.States;
using UnityEngine;

namespace Egress.Scripts.Combat {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(CombatTargeter))]
    public class PlayerCombatController : MonoBehaviour {
        #region Inspector Fields

        [Header("Combat Approach")]
        [SerializeField, Min(0f)]
        private float approachStopDistance = 1.2f;

        [SerializeField, Min(0f)]
        private float approachSpeed = 14f;

        [SerializeField, Min(0.01f)]
        private float approachAcceleration = 55f;

        [SerializeField, Min(0f)]
        private float approachTurnSpeed = 900f;

        [SerializeField, Min(0.05f)]
        private float approachDuration = 0.65f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        #region Private Fields

        private PlayerController _playerController;
        private CombatTargeter _combatTargeter;

        private EventBinding<CombatAttackRequestedEvent> _attackBinding;
        private EventBinding<CombatAttackCompletedEvent> _attackCompletedBinding;

        private ICombatTarget _activeTarget;

        private bool _attackInProgress;
        private bool _approachInProgress;
        private bool _animationCompleted;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _playerController = GetComponent<PlayerController>();
            _combatTargeter = GetComponent<CombatTargeter>();
        }

        private void OnEnable() {
            _attackBinding =
                new EventBinding<CombatAttackRequestedEvent>(
                    HandleAttackRequested
                );

            _attackCompletedBinding =
                new EventBinding<CombatAttackCompletedEvent>(
                    HandleAttackCompleted
                );

            EventBus<CombatAttackRequestedEvent>.AddBinding(
                _attackBinding
            );

            EventBus<CombatAttackCompletedEvent>.AddBinding(
                _attackCompletedBinding
            );
        }

        private void OnDisable() {
            if (_attackBinding != null) {
                EventBus<CombatAttackRequestedEvent>.RemoveBinding(
                    _attackBinding
                );

                _attackBinding = null;
            }

            if (_attackCompletedBinding != null) {
                EventBus<CombatAttackCompletedEvent>.RemoveBinding(
                    _attackCompletedBinding
                );

                _attackCompletedBinding = null;
            }

            ResetAttackSequence();
        }

        private void Update() {
            if (!_attackInProgress)
                return;

            // The motor and animation run simultaneously.
            // We wait for both to finish before allowing another attack.
            if (_approachInProgress &&
                !_playerController._ctx.Motor.IsCombatApproaching) {

                _approachInProgress = false;

                CustomLogger.Log(
                    showLogs,
                    "Combat approach completed."
                );
            }

            TryCompleteAttackSequence();
        }

        #endregion

        #region Attack Requests

        private void HandleAttackRequested(
            CombatAttackRequestedEvent request
        ) {
            if (request.Attacker != transform)
                return;

            if (_attackInProgress) {
                CustomLogger.Log(
                    showLogs,
                    "Attack request ignored: combat sequence is busy."
                );

                return;
            }

            if (_playerController.CurrentState is DeadState)
                return;

            _attackInProgress = true;
            _animationCompleted = false;
            _approachInProgress = false;

            _activeTarget = IsValidTarget(request.Target)
                ? request.Target
                : null;

            // Start the movement first.
            if (_activeTarget != null)
                _approachInProgress = TryBeginApproach(_activeTarget);

            // IMPORTANT:
            // Start the attack animation immediately.
            // Do not wait for the approach to finish.
            BeginAttackAnimation();

            CustomLogger.Log(
                showLogs,
                _activeTarget != null
                    ? $"Attack started against {_activeTarget.TargetTransform.name}. " +
                      $"Approach active: {_approachInProgress}."
                    : "Free attack started."
            );
        }

        private bool TryBeginApproach(ICombatTarget target) {
            if (_combatTargeter == null ||
                _playerController._ctx == null)
                return false;

            if (!_combatTargeter.TryGetTargetData(
                    target,
                    out CombatTargetData targetData))
                return false;

            return _playerController._ctx.Motor.BeginCombatApproach(
                targetData,
                approachStopDistance,
                approachSpeed,
                approachAcceleration,
                approachTurnSpeed,
                approachDuration
            );
        }

        private void BeginAttackAnimation() {
            EventBus<CombatAttackAcceptedEvent>.Raise(
                new CombatAttackAcceptedEvent(
                    transform,
                    _activeTarget
                )
            );
        }

        #endregion

        #region Attack Completion

        private void HandleAttackCompleted(
            CombatAttackCompletedEvent combatEvent
        ) {
            if (combatEvent.Attacker != transform)
                return;

            if (!_attackInProgress)
                return;

            _animationCompleted = true;

            CustomLogger.Log(
                showLogs,
                "Attack animation completed."
            );

            TryCompleteAttackSequence();
        }

        private void TryCompleteAttackSequence() {
            if (!_attackInProgress)
                return;

            if (!_animationCompleted || _approachInProgress)
                return;

            CustomLogger.Log(
                showLogs,
                "Attack sequence completely finished. Ready for next attack."
            );

            ResetAttackSequence();
        }

        private void ResetAttackSequence() {
            _attackInProgress = false;
            _approachInProgress = false;
            _animationCompleted = false;
            _activeTarget = null;
        }

        #endregion

        #region Validation

        private bool IsValidTarget(ICombatTarget target) {
            if (!CombatTargetRegistry.IsValid(target))
                return false;

            return target.IsTargetable &&
                   target.TargetTransform != null &&
                   target.CanBeTargetedBy(transform);
        }

        #endregion
    }
}
