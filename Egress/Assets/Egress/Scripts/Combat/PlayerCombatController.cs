
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombatController : MonoBehaviour {
        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        private EventBinding<CombatAttackRequestedEvent> _attackBinding;

        private void OnEnable() {
            _attackBinding =
                new EventBinding<CombatAttackRequestedEvent>(
                    HandleAttackRequested
                );

            EventBus<CombatAttackRequestedEvent>.AddBinding(
                _attackBinding
            );
        }

        private void OnDisable() {
            if (_attackBinding == null)
                return;

            EventBus<CombatAttackRequestedEvent>.RemoveBinding(
                _attackBinding
            );

            _attackBinding = null;
        }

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

            CustomLogger.Log(
                showLogs,
                target != null
                    ? $"Attack accepted against {target.TargetTransform.name}."
                    : "Free attack accepted."
            );
        }

        private bool IsValidTarget(ICombatTarget target) {
            if (!CombatTargetRegistry.IsValid(target))
                return false;

            return target.IsTargetable &&
                   target.TargetTransform != null &&
                   target.CanBeTargetedBy(transform);
        }
    }
}
