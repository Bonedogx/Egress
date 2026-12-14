using System.Collections.Generic;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat.Hitboxes {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class Hitbox : MonoBehaviour {
        [Header("References")]
        [SerializeField] private Transform attackerRoot;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        private Collider _collider;

        // Prevents multiple hurtboxes on the same target
        // from registering multiple hits in one activation.
        private readonly HashSet<ICombatTarget> _hitTargets = new();

        private void Awake() {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
            _collider.enabled = false;

            if (attackerRoot == null) {
                PlayerController controller =
                    GetComponentInParent<PlayerController>();

                attackerRoot = controller != null
                    ? controller.transform
                    : transform.root;
            }
        }

        #region Public API

        public void EnableHitbox() {
            if (_collider == null || attackerRoot == null)
                return;

            _hitTargets.Clear();
            _collider.enabled = true;

            Log("Hitbox enabled.");
        }

        public void DisableHitbox() {
            if (_collider == null)
                return;

            _collider.enabled = false;

            Log("Hitbox disabled.");
        }

        #endregion

        #region Collision

        private void OnTriggerEnter(Collider other) {
            if (!_collider.enabled || attackerRoot == null)
                return;

            Hurtbox hurtbox = other.GetComponentInParent<Hurtbox>();

            if (hurtbox == null || !hurtbox.isActiveAndEnabled)
                return;

            ICombatTarget target = hurtbox.Owner;

            if (!IsValidTarget(target))
                return;

            // Never hit ourselves.
            if (target.TargetTransform.root == attackerRoot.root)
                return;

            if (!_hitTargets.Add(target))
                return;

            EventBus<CombatHitDetectedEvent>.Raise(
                new CombatHitDetectedEvent(
                    attackerRoot,
                    target,
                    hurtbox
                )
            );

            Log($"Hit detected: {target.TargetTransform.name}");
        }

        private bool IsValidTarget(ICombatTarget target) {
            return CombatTargetRegistry.IsValid(target) &&
                   target.IsTargetable &&
                   target.TargetTransform != null &&
                   target.CanBeTargetedBy(attackerRoot);
        }

        #endregion

        private void OnDisable() {
            if (_collider != null)
                _collider.enabled = false;

            _hitTargets.Clear();
        }

        private void Log(string message) {
            if (showLogs)
                Debug.Log($"Hitbox ({name}): {message}", this);
        }
    }
}
