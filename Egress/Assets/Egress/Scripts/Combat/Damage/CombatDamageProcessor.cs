
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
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

        private void Awake() {
            if (attackerRoot == null)
                attackerRoot = transform;
        }

        private void OnEnable() {
            _hitDetectedBinding =
                new EventBinding<CombatHitDetectedEvent>(
                    HandleHitDetected
                );

            EventBus<CombatHitDetectedEvent>.AddBinding(
                _hitDetectedBinding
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

        private void HandleHitDetected(CombatHitDetectedEvent hit) {
            if (attackerRoot == null || hit.Attacker != attackerRoot)
                return;

            if (hit.Target == null ||
                !CombatTargetRegistry.IsValid(hit.Target))
                return;

            if (!hit.Target.IsTargetable ||
                hit.Target.TargetTransform == null ||
                !hit.Target.CanBeTargetedBy(attackerRoot))
                return;

            if (hit.Hurtbox == null) {
                CustomLogger.LogWarning(
                    showLogs,
                    "Hit detected without a Hurtbox."
                );

                return;
            }

            IDamageable damageable = FindDamageable(
                hit.Target.TargetTransform
            );

            if (damageable == null) {
                CustomLogger.LogWarning(
                    showLogs,
                    $"'{hit.Target.TargetTransform.name}' was hit, " +
                    "but no IDamageable component was found."
                );

                return;
            }

            if (!damageable.CanReceiveDamage)
                return;

            DamageInfo damageInfo = new DamageInfo(
                baseDamage,
                hit.Attacker,
                hit.Hurtbox,
                hit.HitPoint,
                hit.HitDirection
            );

            damageable.ReceiveDamage(damageInfo);

            CustomLogger.Log(
                showLogs,
                $"Applied {damageInfo.Amount:F1} damage to " +
                $"{hit.Target.TargetTransform.name}. " +
                $"Region: {damageInfo.Region}."
            );
        }

        private IDamageable FindDamageable(Transform targetTransform) {
            MonoBehaviour[] components =
                targetTransform.GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components) {
                if (component is IDamageable damageable)
                    return damageable;
            }

            return null;
        }
    }
}
