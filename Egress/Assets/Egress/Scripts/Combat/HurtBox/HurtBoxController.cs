
using System.Collections.Generic;
using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Combat.Hitboxes {
    [DisallowMultipleComponent]
    public class HurtboxController : MonoBehaviour {
        #region Inspector Fields

        [Header("Settings")]
        [SerializeField] private bool startEnabled = true;

        [Tooltip("Include Hurtboxes on inactive child GameObjects.")]
        [SerializeField] private bool includeInactive = true;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        #endregion

        #region Private Fields

        private readonly List<Hurtbox> _hurtboxes = new();

        private ICombatTarget _owner;

        private bool _hurtboxesEnabled;
        private bool _initialized;

        #endregion

        #region Public Properties

        public ICombatTarget Owner => _owner;

        public IReadOnlyList<Hurtbox> Hurtboxes => _hurtboxes;

        public bool AreHurtboxesEnabled => _hurtboxesEnabled;

        public int HurtboxCount => _hurtboxes.Count;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _hurtboxesEnabled = startEnabled;
            _initialized = true;

            RefreshHurtboxes();
        }

        private void OnEnable() {
            if (!_initialized)
                return;

            RefreshHurtboxes();
            ApplyEnabledState();
        }

        private void OnDisable() {
            ApplyColliderState(false);
        }

        #endregion

        #region Collection

        /// <summary>
        /// Finds all Hurtboxes belonging to this controller.
        /// Call again after adding or removing Hurtboxes at runtime.
        /// </summary>
        public void RefreshHurtboxes() {
            _hurtboxes.Clear();

            ResolveOwner();

            Hurtbox[] found =
                GetComponentsInChildren<Hurtbox>(includeInactive);

            foreach (Hurtbox hurtbox in found) {
                if (hurtbox == null)
                    continue;

                // Do not collect Hurtboxes managed by a nested controller.
                HurtboxController nearestController =
                    hurtbox.GetComponentInParent<HurtboxController>();

                if (nearestController != this)
                    continue;

                if (_owner != null)
                    hurtbox.AssignOwner(_owner);

                _hurtboxes.Add(hurtbox);
            }

            ApplyEnabledState();

            if (_hurtboxes.Count == 0) {
                LogWarning("No child Hurtboxes were found.");
                return;
            }

            Log($"Found {_hurtboxes.Count} Hurtboxes.");

            if (_owner == null) {
                LogWarning(
                    "No ICombatTarget was found on this object or its parents. " +
                    "Individual Hurtboxes must have their own valid owner."
                );
            }
        }

        private void ResolveOwner() {
            _owner = null;

            MonoBehaviour[] behaviours = GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour behaviour in behaviours) {
                if (behaviour is ICombatTarget target) {
                    _owner = target;
                    return;
                }
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Enables or disables every Hurtbox managed by this controller.
        /// </summary>
        public void SetHurtboxesEnabled(bool enabled) {
            _hurtboxesEnabled = enabled;
            ApplyEnabledState();

            Log(enabled
                ? "All Hurtboxes enabled."
                : "All Hurtboxes disabled."
            );
        }

        public void EnableHurtboxes() {
            SetHurtboxesEnabled(true);
        }

        public void DisableHurtboxes() {
            SetHurtboxesEnabled(false);
        }

        /// <summary>
        /// Returns the first Hurtbox matching the requested region.
        /// </summary>
        public bool TryGetHurtbox(
            HurtboxRegion region,
            out Hurtbox hurtbox
        ) {
            foreach (Hurtbox candidate in _hurtboxes) {
                if (candidate == null)
                    continue;

                if (candidate.Region != region)
                    continue;

                hurtbox = candidate;
                return true;
            }

            hurtbox = null;
            return false;
        }

        #endregion

        #region Internal State

        private void ApplyEnabledState() {
            ApplyColliderState(
                _hurtboxesEnabled && isActiveAndEnabled
            );
        }

        private void ApplyColliderState(bool enabled) {
            foreach (Hurtbox hurtbox in _hurtboxes) {
                if (hurtbox == null)
                    continue;

                hurtbox.SetColliderEnabled(enabled);
            }
        }

        #endregion

        #region Logging

        private void Log(string message) {
            if (showLogs)
                Debug.Log($"HurtboxController ({name}): {message}", this);
        }

        private void LogWarning(string message) {
            if (showLogs)
                Debug.LogWarning(
                    $"HurtboxController ({name}): {message}",
                    this
                );
        }

        #endregion
    }
}
