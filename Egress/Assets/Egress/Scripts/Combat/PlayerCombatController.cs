using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombatController : MonoBehaviour {
        #region Inspector Fields

        [Header("Attack Settings")]
        [SerializeField, Min(0f)]
        private float attackRange = 1.8f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        #region Private Fields

        private EventBinding<CombatAttackRequestedEvent> _attackBinding;
        private EventBinding<CombatAttackImpactEvent> _impactBinding;
        private EventBinding<CombatHitDetectedEvent> _hitDetectedBinding;

        #endregion

        #region Unity Lifecycle

        private void OnEnable() {
            _attackBinding =
                new EventBinding<CombatAttackRequestedEvent>(
                    HandleAttackRequested
                );

            _impactBinding =
                new EventBinding<CombatAttackImpactEvent>(
                    HandleAttackImpact
                );

            EventBus<CombatAttackRequestedEvent>.AddBinding(
                _attackBinding
            );

            EventBus<CombatAttackImpactEvent>.AddBinding(
                _impactBinding
            );
            
            _hitDetectedBinding =
                new EventBinding<CombatHitDetectedEvent>(HandleHitDetected);

            EventBus<CombatHitDetectedEvent>.AddBinding(
                _hitDetectedBinding
            );
        }

        private void OnDisable() {
            if (_attackBinding != null) {
                EventBus<CombatAttackRequestedEvent>.RemoveBinding(
                    _attackBinding
                );

                _attackBinding = null;
            }

            if (_impactBinding != null) {
                EventBus<CombatAttackImpactEvent>.RemoveBinding(
                    _impactBinding
                );

                _impactBinding = null;
            }
            
            if (_hitDetectedBinding != null) {
                EventBus<CombatHitDetectedEvent>.RemoveBinding(
                    _hitDetectedBinding
                );

                _hitDetectedBinding = null;
            }
        }

        #endregion

        #region Attack Request

        private void HandleAttackRequested(
            CombatAttackRequestedEvent request
        ) {
            if (request.Attacker != transform)
                return;
            

            ICombatTarget target = request.Target;

            if (!IsValidTarget(target))
                target = null;

            EventBus<CombatAttackAcceptedEvent>.Raise(
                new CombatAttackAcceptedEvent(
                    transform,
                    target
                )
            );

            if (!showLogs)
                return;

            Debug.Log(target != null
                    ? $"PlayerCombatController: Attack accepted against {target.TargetTransform.name}."
                    : "PlayerCombatController: Free attack accepted.", this
            );
        }

        #endregion

        #region Attack Impact

        private void HandleAttackImpact(
            CombatAttackImpactEvent impact
        ) {
            if (impact.Attacker != transform)
                return;

            ICombatTarget target = impact.Target;

            if (target == null) {
                LogAttack("Free attack reached its impact point.");
                return;
            }

            // The target may have been disabled or destroyed
            // between the attack request and the impact.
            if (!IsValidTarget(target)) {
                LogAttack("Attack missed: target is no longer valid.");
                return;
            }

            Transform targetPoint = target.TargetPoint != null
                ? target.TargetPoint
                : target.TargetTransform;

            float distance = Vector3.Distance(
                transform.position,
                targetPoint.position
            );

            if (distance > attackRange) {
                LogAttack(
                    $"Attack missed: target is out of range. " +
                    $"Distance: {distance:F2}, Range: {attackRange:F2}."
                );

                return;
            }

            LogAttack(
                $"Attack connected with {target.TargetTransform.name}. " +
                $"Distance: {distance:F2}."
            );
        }

        #endregion
        
        #region Hit Detection
        
        private void HandleHitDetected(CombatHitDetectedEvent hit) {
            if (hit.Attacker != transform)
                return;

            if (!IsValidTarget(hit.Target))
                return;

            LogAttack(
                $"Hitbox connected with {hit.Target.TargetTransform.name}. " +
                $"Hurtbox: {hit.Hurtbox.name}."
            );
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

        private void LogAttack(string message) {
            if (showLogs)
                Debug.Log($"PlayerCombatController: {message}", this);
        }

        #endregion
    }
}