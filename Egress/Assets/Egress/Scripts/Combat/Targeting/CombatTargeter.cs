
using Blackbox.Core.Logger;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class CombatTargeter : MonoBehaviour {
        #region Inspector Fields
        

        [Header("Detection")]
        [SerializeField] private Transform detectionOrigin;
        [SerializeField] private LayerMask targetLayers = ~0;

        [SerializeField, Min(0.1f)] private float detectionRadius = 3f;
        [SerializeField, Min(0.1f)] private float detectionDistance = 10f;
        [SerializeField, Min(0f)] private float detectionOriginHeight = 1.1f;
        [SerializeField, Range(0f, 1f)] private float stickDeadzone = 0.2f;

        [Header("Target Retention")]
        [SerializeField, Min(0.1f)] private float targetHoldRadius = 3.5f;
        [SerializeField, Range(0f, 180f)] private float nearbyTargetAngle = 75f;

        [Header("Debug")]
        [SerializeField] private bool showGizmos = true;
        [SerializeField] private bool showLogs;

        #endregion

        #region Private Fields

        private PlayerController _playerController;

        private ICombatTarget _currentTarget;

        private Vector3 _inputDirection;
        private Vector3 _castOrigin;

        private Vector3 _lastHitPoint;
        private bool _hasHit;

        #endregion

        #region Properties

        public ICombatTarget CurrentTarget => _currentTarget;

        public Transform CurrentTargetTransform =>
            IsValidTarget(_currentTarget)
                ? _currentTarget.TargetTransform
                : null;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            _playerController = GetComponent<PlayerController>();
        }

        private void Update() {
            ValidateCurrentTarget();

            Vector2 input = _playerController.TargetSelectionInput;

            // Keep the current target while it remains close enough.
            if (input.sqrMagnitude < stickDeadzone * stickDeadzone) {
                _inputDirection = Vector3.zero;
                _hasHit = false;

                RetainCurrentTarget();
                return;
            }

            _inputDirection = GetWorldDirection(input);

            if (_inputDirection.sqrMagnitude < 0.0001f)
                return;

            _castOrigin = GetDetectionOrigin();

            // First try the existing directional targeting system.
            if (Physics.SphereCast(
                    _castOrigin,
                    detectionRadius,
                    _inputDirection,
                    out RaycastHit hit,
                    detectionDistance,
                    targetLayers,
                    QueryTriggerInteraction.Collide)) {
                _hasHit = true;
                _lastHitPoint = hit.point;

                ICombatTarget target = FindTarget(hit.collider);

                if (IsValidTarget(target)) {
                    SetCurrentTarget(target);
                    return;
                }
            }
            else {
                _hasHit = false;
            }

            // A missed directional cast does not mean the target
            // has been lost. Keep it while it is within range.
            if (IsCurrentTargetWithinHoldRadius())
                return;

            // The player may already be overlapping the target,
            // which means the SphereCast cannot detect it.
            ICombatTarget nearbyTarget =
                FindNearbyTarget(_inputDirection);

            SetCurrentTarget(nearbyTarget);
        }

        #endregion

        #region Target Detection

        private Vector3 GetWorldDirection(Vector2 input) {
            Transform orientation = _playerController._ctx != null
                ? _playerController._ctx.Orientation
                : null;

            if (orientation == null) {
                Camera mainCamera = Camera.main;
                orientation = mainCamera != null
                    ? mainCamera.transform
                    : transform;
            }

            Vector3 forward = orientation.forward;
            Vector3 right = orientation.right;

            // Ignore camera pitch.
            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            Vector3 direction =
                forward * input.y +
                right * input.x;

            return direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : Vector3.zero;
        }

        private Vector3 GetDetectionOrigin() {
            return detectionOrigin != null
                ? detectionOrigin.position
                : transform.position + Vector3.up * detectionOriginHeight;
        }

        private ICombatTarget FindTarget(Collider targetCollider) {
            if (targetCollider == null)
                return null;

            MonoBehaviour[] components =
                targetCollider.GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components) {
                if (component is ICombatTarget target &&
                    IsValidTarget(target)) {
                    return target;
                }
            }

            return null;
        }

        private ICombatTarget FindNearbyTarget(Vector3 direction) {
            Collider[] overlaps = Physics.OverlapSphere(
                _castOrigin,
                targetHoldRadius,
                targetLayers,
                QueryTriggerInteraction.Collide
            );

            ICombatTarget bestTarget = null;
            float bestDistance = float.MaxValue;

            float minimumAlignment =
                Mathf.Cos(nearbyTargetAngle * Mathf.Deg2Rad);

            foreach (Collider overlap in overlaps) {
                ICombatTarget target = FindTarget(overlap);

                if (!IsValidTarget(target))
                    continue;

                Vector3 toTarget =
                    target.TargetTransform.position - transform.position;

                toTarget.y = 0f;

                float distance = toTarget.magnitude;

                if (distance > targetHoldRadius || distance < 0.01f)
                    continue;

                float alignment = Vector3.Dot(
                    direction,
                    toTarget.normalized
                );

                // Avoid acquiring targets behind the input direction.
                if (alignment < minimumAlignment)
                    continue;

                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                bestTarget = target;
            }

            return bestTarget;
        }

        #endregion

        #region Target Retention

        private bool IsCurrentTargetWithinHoldRadius() {
            if (!IsValidTarget(_currentTarget))
                return false;

            return GetTargetDistance(_currentTarget) <= targetHoldRadius;
        }

        private float GetTargetDistance(ICombatTarget target) {
            Vector3 difference =
                target.TargetTransform.position - transform.position;

            difference.y = 0f;

            return difference.magnitude;
        }

        private void RetainCurrentTarget() {
            if (ReferenceEquals(_currentTarget, null))
                return;

            if (!IsCurrentTargetWithinHoldRadius())
                SetCurrentTarget(null);
        }

        private bool IsValidTarget(ICombatTarget target) {
            if (ReferenceEquals(target, null))
                return false;

            return target.IsTargetable &&
                   target.TargetTransform != null &&
                   target.CanBeTargetedBy(transform);
        }

        private void ValidateCurrentTarget() {
            if (ReferenceEquals(_currentTarget, null))
                return;

            if (!IsValidTarget(_currentTarget))
                SetCurrentTarget(null);
        }

        private void SetCurrentTarget(ICombatTarget target) {
            if (ReferenceEquals(_currentTarget, target))
                return;

            _currentTarget = target;

            CustomLogger.Log(
                showLogs,
                target != null
                    ? $"Combat target changed: {target.TargetTransform.name}."
                    : "Combat target cleared."
            );
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected() {
            if (!showGizmos)
                return;

            Vector3 origin = detectionOrigin != null
                ? detectionOrigin.position
                : transform.position + Vector3.up * detectionOriginHeight;

            Vector3 direction = _inputDirection.sqrMagnitude > 0.0001f
                ? _inputDirection
                : GetPreviewDirection();

            Vector3 endpoint =
                origin + direction * detectionDistance;

            Vector3 side = Vector3.Cross(
                direction,
                Vector3.up
            ).normalized;

            if (side.sqrMagnitude < 0.0001f)
                side = Vector3.right;

            // Directional SphereCast.
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(origin, detectionRadius);
            Gizmos.DrawWireSphere(endpoint, detectionRadius);

            Gizmos.DrawLine(
                origin + side * detectionRadius,
                endpoint + side * detectionRadius
            );

            Gizmos.DrawLine(
                origin - side * detectionRadius,
                endpoint - side * detectionRadius
            );

            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(origin, direction * 1.5f);

            if (_hasHit) {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(_lastHitPoint, 0.12f);
            }

            // Nearby acquisition and retention radius.
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(origin, targetHoldRadius);

            Transform targetPoint = GetTargetPoint(_currentTarget);

            if (targetPoint != null) {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(targetPoint.position, 0.25f);
            }
        }

        private Vector3 GetPreviewDirection() {
            Transform orientation = _playerController != null &&
                                    _playerController._ctx != null
                ? _playerController._ctx.Orientation
                : transform;

            if (orientation == null)
                return transform.forward;

            Vector3 direction = orientation.forward;
            direction.y = 0f;

            return direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : transform.forward;
        }

        private static Transform GetTargetPoint(ICombatTarget target) {
            if (ReferenceEquals(target, null))
                return null;

            return target.TargetPoint != null
                ? target.TargetPoint
                : target.TargetTransform;
        }

        #endregion
    }
}
