using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class CombatTargeter : MonoBehaviour {
        #region Inspector Fields
        [Header("Target Selection")]
        [SerializeField] private Camera targetCamera;

        [SerializeField, Min(1f)]
        private float selectionRange = 12f;

        [SerializeField, Range(0f, 1f)]
        private float stickDeadzone = 0.25f;

        [Tooltip("Minimum alignment between the stick direction and the target's screen direction.")]
        [SerializeField, Range(0f, 1f)]
        private float minimumDirectionAlignment = 0.35f;

        [Tooltip("Small penalty that favors closer targets.")]
        [SerializeField, Min(0f)]
        private float distancePenalty = 0.12f;

        [Tooltip("Prevents small score changes from constantly switching targets.")]
        [SerializeField, Min(0f)]
        private float switchHysteresis = 0.08f;

        [SerializeField, Min(0f)]
        private float screenOriginHeight = 1.1f;

        [Header("Debug")]
        [SerializeField] private bool showDebug = true;
        [SerializeField] private string currentTargetName = "None";
        #endregion

        #region Private Fields
        private PlayerController _playerController;
        private ICombatTarget _currentTarget;
        #endregion

        #region Properties
        public ICombatTarget CurrentTarget => _currentTarget;

        public Transform CurrentTargetPoint =>
            GetTargetPoint(_currentTarget);
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            _playerController = GetComponent<PlayerController>();

            if (targetCamera == null)
                targetCamera = Camera.main;
        }

        private void Update() {
            ValidateCurrentTarget();

            if (targetCamera == null)
                return;

            Vector2 input = _playerController.TargetSelectionInput;

            if (input.sqrMagnitude < stickDeadzone * stickDeadzone)
                return;

            SelectTarget(input.normalized);
        }
        #endregion

        #region Public API
        public void SelectTarget(Vector2 direction) {
            if (direction.sqrMagnitude < 0.001f)
                return;

            Vector3 origin =
                transform.position + Vector3.up * screenOriginHeight;

            Vector3 playerScreen =
                targetCamera.WorldToScreenPoint(origin);

            if (playerScreen.z <= 0f)
                return;

            ICombatTarget bestTarget = null;

            float bestScore = float.NegativeInfinity;
            float currentScore = float.NegativeInfinity;

            foreach (ICombatTarget candidate in CombatTargetRegistry.Targets) {
                if (!IsValidCandidate(candidate))
                    continue;

                Transform point = GetTargetPoint(candidate);

                float distance =
                    Vector3.Distance(transform.position, candidate.TargetTransform.position);

                Vector3 targetScreen =
                    targetCamera.WorldToScreenPoint(point.position);

                Vector3 viewport =
                    targetCamera.WorldToViewportPoint(point.position);

                // Only select targets currently visible on screen.
                if (targetScreen.z <= 0f ||
                    viewport.x < 0f || viewport.x > 1f ||
                    viewport.y < 0f || viewport.y > 1f)
                    continue;

                Vector2 screenDirection = new Vector2(
                    targetScreen.x - playerScreen.x,
                    targetScreen.y - playerScreen.y
                );

                if (screenDirection.sqrMagnitude < 0.001f)
                    continue;

                screenDirection.Normalize();

                // Compare the right-stick direction with the
                // direction of the target on the player's screen.
                float alignment = Vector2.Dot(
                    direction,
                    screenDirection
                );

                if (alignment < minimumDirectionAlignment)
                    continue;

                float distanceScore = distance / selectionRange;

                float score =
                    alignment - distanceScore * distancePenalty;

                if (candidate == _currentTarget)
                    currentScore = score;

                if (score > bestScore) {
                    bestScore = score;
                    bestTarget = candidate;
                }
            }

            // Keep the current selection unless another target
            // is meaningfully better.
            if (_currentTarget != null &&
                bestTarget != null &&
                bestTarget != _currentTarget &&
                currentScore > float.NegativeInfinity &&
                bestScore < currentScore + switchHysteresis) {

                bestTarget = _currentTarget;
            }

            // Keep the previous target if there isn't a valid
            // candidate in the selected direction.
            if (bestTarget != null)
                SetCurrentTarget(bestTarget);
        }
        #endregion

        #region Private API
        private bool IsValidCandidate(ICombatTarget target) {
            if (!CombatTargetRegistry.IsValid(target) ||
                !target.IsTargetable ||
                !target.CanBeTargetedBy(transform) ||
                target.TargetTransform == null)
                return false;

            float distance = Vector3.Distance(
                transform.position,
                target.TargetTransform.position
            );

            return distance <= selectionRange &&
                   GetTargetPoint(target) != null;
        }

        private void ValidateCurrentTarget() {
            if (_currentTarget == null)
                return;

            if (!IsValidCandidate(_currentTarget)) {
                SetCurrentTarget(null);
                return;
            }

            Vector3 viewport = targetCamera != null
                ? targetCamera.WorldToViewportPoint(
                    GetTargetPoint(_currentTarget).position
                )
                : Vector3.zero;

            if (targetCamera == null ||
                viewport.z <= 0f ||
                viewport.x < 0f || viewport.x > 1f ||
                viewport.y < 0f || viewport.y > 1f) {

                SetCurrentTarget(null);
            }
        }

        private static Transform GetTargetPoint(ICombatTarget target) {
            if (ReferenceEquals(target, null))
                return null;

            return target.TargetPoint != null
                ? target.TargetPoint
                : target.TargetTransform;
        }

        private void SetCurrentTarget(ICombatTarget target) {
            if (_currentTarget == target)
                return;

            ICombatTarget previous = _currentTarget;
            _currentTarget = target;

            currentTargetName = target != null
                ? target.TargetTransform.name
                : "None";

            if (showDebug) {
                Debug.Log(
                    target != null
                        ? $"Combat Target: {currentTargetName}"
                        : "Combat Target: None",
                    this
                );
            }

            EventBus<CombatTargetChangedEvent>.Raise(
                new CombatTargetChangedEvent(
                    this,
                    previous,
                    target
                )
            );
        }
        #endregion

        #region Gizmos
        private void OnDrawGizmosSelected() {
            if (_currentTarget == null)
                return;

            Transform point = GetTargetPoint(_currentTarget);

            if (point == null)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(
                transform.position + Vector3.up * screenOriginHeight,
                point.position
            );

            Gizmos.DrawSphere(point.position, 0.12f);
        }
        #endregion
    }
}