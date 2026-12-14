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
        [Header("Debug")]
        [SerializeField] private bool showLogs = true;
        #endregion

        #region Private Fields
        private EventBinding<CombatAttackRequestedEvent> _attackBinding;
        #endregion

        #region Unity Lifecycle
        private void OnEnable() {
            _attackBinding = new EventBinding<CombatAttackRequestedEvent>(HandleAttackRequested);
            EventBus<CombatAttackRequestedEvent>.AddBinding(_attackBinding);
        }

        private void OnDisable() {
            if (_attackBinding != null) {
                EventBus<CombatAttackRequestedEvent>.RemoveBinding(_attackBinding);
                _attackBinding = null;
            }
        }
        #endregion

        #region Private API
        private void HandleAttackRequested(CombatAttackRequestedEvent request) {
            // This event bus is global, so only handle requests
            // belonging to this player.
            if (request.Attacker != transform)
                return;

            ICombatTarget target = request.Target;

            // Revalidate the target when the attack is received.
            if (!IsValidTarget(target))
                target = null;

            EventBus<CombatAttackAcceptedEvent>.Raise(new CombatAttackAcceptedEvent(transform, target));

            if (!showLogs)
                return;

            Debug.Log(target != null
                    ? $"PlayerCombatController: Attack accepted against {target.TargetTransform.name}."
                    : "PlayerCombatController: Free attack accepted.",
                this);
        }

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