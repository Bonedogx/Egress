
using Blackbox.Core.Logger;
using Blackbox.Core.Timers;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using Egress.Scripts.Player.PlayerAnimation;
using Egress.Scripts.Player.States;
using UnityEngine;

namespace Egress.Scripts.Combat {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(CombatTargeter))]
    public class PlayerCombatController : MonoBehaviour {
        #region Inspector Fields

        [Header("Attack")]
        [SerializeField, Min(0.1f)]
        private float attackDuration = 0.85f;

        [Header("Movement")]
        [SerializeField, Min(0f)]
        private float approachStopDistance = 1.2f;

        [SerializeField, Min(0f)]
        private float approachSpeed = 14f;

        [SerializeField, Min(0.1f)]
        private float approachAcceleration = 55f;

        [SerializeField, Min(0f)]
        private float approachTurnSpeed = 900f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        #region Private Fields

        private PlayerController _playerController;
        private CombatTargeter _targeter;
        private PlayerAnimationDriver _animationDriver;

        private CountdownTimer _attackTimer;

        private ICombatTarget _lockedTarget;

        private bool _isAttacking;

        #endregion

        #region Properties

        public bool IsAttacking => _isAttacking;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _playerController = GetComponent<PlayerController>();
            _targeter = GetComponent<CombatTargeter>();
            _animationDriver = GetComponentInChildren<PlayerAnimationDriver>();

            _attackTimer = new CountdownTimer(attackDuration);
        }

        private void Start() {
            if (_animationDriver == null) {
                CustomLogger.LogError(
                    showLogs,
                    "PlayerCombatController requires a PlayerAnimationDriver in its children."
                );

                enabled = false;
            }
        }

        private void Update() {
            if (!_isAttacking)
                return;

            // Death interrupts an attack.
            if (_playerController.CurrentState is DeadState) {
                EndAttack();
                return;
            }

            if (_attackTimer.isFinished)
                EndAttack();
        }

        private void OnDisable() {
            _isAttacking = false;
            _lockedTarget = null;

            _attackTimer?.Stop();

            if (_playerController != null &&
                _playerController._ctx != null) {
                _playerController._ctx.Motor.EndCombatMovement();
            }
        }

        private void OnDestroy() {
            _attackTimer?.Stop();
        }

        #endregion

        #region Attack

        public void Attack() {
            if (_isAttacking || _playerController.CurrentState is DeadState || !_playerController._ctx.IsGrounded)
                return;

            ICombatTarget target = GetCurrentTarget();

            Transform targetPoint = target != null 
                ? target.TargetPoint != null 
                    ? target.TargetPoint : target.TargetTransform : null;

            float distance = target != null 
                ? Vector3.Distance(transform.position, targetPoint.position) : 0f;

            float attackDuration = _animationDriver.GetAttackDuration(
                target != null,
                distance
            );

            if (!_animationDriver.PlayAttack(target != null, distance))
                return;

            _isAttacking = true;
            _lockedTarget = target;

            if (_lockedTarget != null) {
                _playerController._ctx.Motor.BeginCombatMovement(
                    _lockedTarget.TargetTransform,
                    targetPoint,
                    approachStopDistance,
                    approachSpeed,
                    approachAcceleration,
                    approachTurnSpeed
                );
            }
            else {
                _playerController._ctx.Motor.EndCombatMovement();
            }

            _attackTimer.Reset(attackDuration);
            _attackTimer.Start();

            CustomLogger.Log(
                showLogs,
                $"Attack started. Duration: {attackDuration:F2}s"
            );
        }

        private void EndAttack() {
            if (!_isAttacking)
                return;

            _isAttacking = false;

            _attackTimer.Stop();

            _playerController._ctx.Motor.EndCombatMovement();

            _animationDriver.EndAttack();

            CustomLogger.Log(
                showLogs,
                "Attack finished."
            );

            _lockedTarget = null;
        }

        #endregion

        #region Validation

        private bool IsValidTarget(ICombatTarget target) {
            if (ReferenceEquals(target, null))
                return false;

            return target.IsTargetable &&
                   target.TargetTransform != null &&
                   target.CanBeTargetedBy(transform);
        }

        #endregion
        
        #region Private API
        
        private ICombatTarget GetCurrentTarget() {
            if (_targeter == null)
                return null;

            ICombatTarget target = _targeter.CurrentTarget;

            if (target == null ||
                target.TargetTransform == null ||
                !target.IsTargetable ||
                !target.CanBeTargetedBy(transform))
                return null;

            return target;
        }
        
        #endregion
    }
}
