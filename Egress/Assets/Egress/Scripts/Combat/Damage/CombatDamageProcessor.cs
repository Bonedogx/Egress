
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat.Damage {
    [DisallowMultipleComponent]
    public class CombatDamageProcessor : MonoBehaviour {
        #region Inspector Fields

        [Header("References")]
        [SerializeField] private Transform attackerRoot;

        [Header("Damage")]
        [SerializeField, Min(0f)]
        private float baseDamage = 10f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        private EventBinding<CombatHitDetectedEvent> _hitDetectedBinding;

        #region Unity Lifecycle

        private void Awake() {
            if (attackerRoot == null) {
                PlayerController controller =
                    GetComponentInParent<PlayerController>();

                attackerRoot = controller != null
                    ? controller.transform
                    : transform.root;
            }
        }

        private void OnEnable() {
            if (_hitDetectedBinding != null)
                return;

            _hitDetectedBinding =
                new EventBinding<CombatHitDetectedEvent>(
                    HandleHitDetected
                );

            EventBus<CombatHitDetectedEvent>.AddBinding(
                _hitDetectedBinding
            );

            CustomLogger.Log(
                showLogs,
                $"Damage processor listening. Attacker: {attackerRoot.name}"
            );
        }

        private void OnDisable() {
            if (_hitDetectedBinding == null)
                return;

            EventBus<CombatHitDetectedEvent>.RemoveBinding(
                _hitDetectedBinding
            );

            _hitDetectedBinding = null;
        }

        #endregion

        #region Hit Handling

        private void HandleHitDetected(CombatHitDetectedEvent hit) {
            CustomLogger.Log(
                showLogs,
                $"Received hit event. Incoming attacker: " +
                $"{GetTransformName(hit.Attacker)}. " +
                $"Processor attacker: {GetTransformName(attackerRoot)}."
            );

            if (!IsSameAttacker(hit.Attacker)) {
                CustomLogger.LogWarning(
                    showLogs,
                    "Ignoring hit because the attacker does not match this processor."
                );

                return;
            }

            if (ReferenceEquals(hit.Target, null) ||
                !CombatTargetRegistry.IsValid(hit.Target)) {

                CustomLogger.LogWarning(
                    showLogs,
                    "Ignoring hit because the combat target is invalid."
                );

                return;
            }

            Transform targetTransform = hit.Target.TargetTransform;

            if (targetTransform == null ||
                !hit.Target.IsTargetable ||
                !hit.Target.CanBeTargetedBy(attackerRoot)) {

                CustomLogger.LogWarning(
                    showLogs,
                    "Ignoring hit because the target is no longer valid."
                );

                return;
            }

            if (hit.Hurtbox == null) {
                CustomLogger.LogWarning(
                    showLogs,
                    "Hit event did not contain a Hurtbox."
                );

                return;
            }

            IDamageable damageable =
                FindDamageable(targetTransform);

            if (damageable == null) {
                CustomLogger.LogWarning(
                    showLogs,
                    $"No IDamageable was found on '{targetTransform.name}' " +
                    "or anywhere in its hierarchy."
                );

                return;
            }

            CustomLogger.Log(
                showLogs,
                $"Found damage receiver: {damageable.GetType().Name}."
            );

            if (!damageable.CanReceiveDamage) {
                CustomLogger.LogWarning(
                    showLogs,
                    $"{targetTransform.name} cannot currently receive damage."
                );

                return;
            }

            DamageInfo damageInfo = new DamageInfo(
                baseDamage,
                hit.Attacker,
                hit.Hurtbox,
                hit.HitPoint,
                hit.HitDirection
            );

            CustomLogger.Log(
                showLogs,
                $"Applying damage. Base: {damageInfo.BaseAmount:F1}, " +
                $"Multiplier: {hit.Hurtbox.DamageMultiplier:F2}, " +
                $"Final: {damageInfo.Amount:F1}."
            );

            damageable.ReceiveDamage(damageInfo);

            CustomLogger.Log(
                showLogs,
                $"Damage delivery completed for {targetTransform.name}."
            );
        }

        #endregion

        #region Helpers

        private bool IsSameAttacker(Transform incomingAttacker) {
            if (incomingAttacker == null || attackerRoot == null)
                return false;

            return incomingAttacker == attackerRoot ||
                   incomingAttacker.root == attackerRoot.root;
        }

        private IDamageable FindDamageable(
            Transform targetTransform
        ) {
            // First search the target and all its children.
            MonoBehaviour[] childComponents =
                targetTransform.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour component in childComponents) {
                if (component is IDamageable damageable)
                    return damageable;
            }

            // Then search parent objects above the target root.
            Transform parent = targetTransform.parent;

            while (parent != null) {
                MonoBehaviour[] components =
                    parent.GetComponents<MonoBehaviour>();

                foreach (MonoBehaviour component in components) {
                    if (component is IDamageable damageable)
                        return damageable;
                }

                parent = parent.parent;
            }

            return null;
        }

        private static string GetTransformName(Transform target) {
            return target != null ? target.name : "None";
        }

        #endregion
    }
}
