
using System;
using System.Collections.Generic;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Player.Controller;
using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class CombatTargeter : MonoBehaviour {
        #region Inspector Fields

        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform detectionOrigin;

        [Header("Directional Detection")]
        [SerializeField, Range(0f, 1f)]
        private float stickDeadzone = 0.2f;

        [SerializeField, Min(0.1f)]
        private float detectionRadius = 3f;

        [SerializeField, Min(0.1f)]
        private float detectionDistance = 10f;

        [SerializeField]
        private LayerMask targetLayers = ~0;

        [SerializeField, Min(0f)]
        private float detectionOriginHeight = 1.1f;

        [Header("Target Switching")]
        [Tooltip("The stick must change by at least this angle before another selection is evaluated.")]
        [SerializeField, Range(5f, 90f)]
        private float minimumStickDirectionChange = 35f;

        [Tooltip("Reject targets too far away from the stick direction.")]
        [SerializeField, Range(0f, 1f)]
        private float minimumDirectionAlignment = 0.2f;

        [Tooltip("Small scoring penalty for targets farther along the cast.")]
        [SerializeField, Range(0f, 1f)]
        private float distancePenalty = 0.08f;

        [Tooltip("Small scoring penalty applied to the currently selected target when considering a switch.")]
        [SerializeField, Range(0f, 0.5f)]
        private float currentTargetPenalty = 0.12f;

        [Header("Gizmos")]
        [SerializeField] private bool showGizmos = true;

        [Header("Debug")]
        [SerializeField] private bool showDebug = true;

        [SerializeField] private Vector2 lastStickInput;
        [SerializeField] private Vector3 lastWorldDirection;
        [SerializeField] private string lastCastHitName = "None";
        [SerializeField] private string lastCastResult = "Waiting for input";
        [SerializeField] private string currentTargetName = "None";

        #endregion

        #region Private Fields

        private PlayerController _playerController;
        private ICombatTarget _currentTarget;

        private Vector2 _lastProcessedStickDirection;
        private bool _hasProcessedStickDirection;

        private RaycastHit[] _castHits = new RaycastHit[32];

        private readonly Dictionary<ICombatTarget, CandidateInfo>
            _candidateByTarget = new();

        private readonly List<CandidateInfo>
            _debugCandidates = new();

        private Vector3 _lastCastOrigin;
        private Vector3 _lastCastDirection;
        private Vector3 _lastHitPoint;

        private Collider _lastHitCollider;

        private bool _hasCastDirection;

        #endregion

        #region Candidate Data

        private struct CandidateInfo {
            public ICombatTarget Target;
            public Transform TargetPoint;
            public Collider Collider;
            public float Alignment;
            public float HitDistance;
            public float Score;
        }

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

            if (_playerController == null)
                return;

            if (targetCamera == null)
                targetCamera = Camera.main;

            Vector2 input =
                _playerController.TargetSelectionInput;

            lastStickInput = input;

            // Re-arm selection after the stick returns to neutral.
            if (input.sqrMagnitude <
                stickDeadzone * stickDeadzone) {

                _hasProcessedStickDirection = false;
                lastCastResult = "Stick returned to deadzone.";
                return;
            }

            Vector2 direction = input.normalized;

            // Do not repeatedly select using an unchanged stick direction.
            // A meaningful direction change is treated as a new selection.
            if (_hasProcessedStickDirection) {
                float minimumDot = Mathf.Cos(
                    minimumStickDirectionChange * Mathf.Deg2Rad
                );

                float directionChange = Vector2.Dot(
                    direction,
                    _lastProcessedStickDirection
                );

                if (directionChange > minimumDot)
                    return;
            }

            _lastProcessedStickDirection = direction;
            _hasProcessedStickDirection = true;

            if (targetCamera == null) {
                lastCastResult = "No target camera assigned.";
                return;
            }

            Vector3 worldDirection =
                GetWorldDirection(direction);

            if (worldDirection.sqrMagnitude < 0.0001f)
                return;

            _lastCastOrigin = GetDetectionOrigin();
            _lastCastDirection = worldDirection;

            lastWorldDirection = worldDirection;
            _hasCastDirection = true;

            PerformTargetCast();
        }

        #endregion

        #region Target Selection

        private void PerformTargetCast() {
            _candidateByTarget.Clear();
            _debugCandidates.Clear();

            _lastHitCollider = null;
            lastCastHitName = "None";

            int hitCount = GetSphereCastHits();

            float nearestHitDistance = float.MaxValue;

            // Examine all hits, not only the first collider.
            // This prevents scenery and unrelated colliders from
            // blocking a valid combat target.
            for (int i = 0; i < hitCount; i++) {
                RaycastHit hit = _castHits[i];

                if (hit.collider == null)
                    continue;

                if (hit.collider.transform.root == transform.root)
                    continue;

                if (hit.distance < nearestHitDistance) {
                    nearestHitDistance = hit.distance;
                    _lastHitCollider = hit.collider;
                    lastCastHitName = hit.collider.name;
                    _lastHitPoint = hit.point;
                }

                ICombatTarget candidate =
                    FindCombatTarget(hit.collider);

                if (!IsValidTarget(candidate))
                    continue;

                Transform point = GetTargetPoint(candidate);

                if (point == null)
                    continue;

                Vector3 toTarget =
                    point.position - _lastCastOrigin;

                toTarget.y = 0f;

                if (toTarget.sqrMagnitude < 0.0001f)
                    continue;

                float alignment = Vector3.Dot(
                    _lastCastDirection,
                    toTarget.normalized
                );

                if (alignment < minimumDirectionAlignment)
                    continue;

                float score = alignment -
                    (hit.distance / detectionDistance) *
                    distancePenalty;

                // Give the current target a small penalty so that
                // a newly indicated target can replace it.
                if (candidate == _currentTarget)
                    score -= currentTargetPenalty;

                CandidateInfo candidateInfo = new CandidateInfo {
                    Target = candidate,
                    TargetPoint = point,
                    Collider = hit.collider,
                    Alignment = alignment,
                    HitDistance = hit.distance,
                    Score = score
                };

                // A target may have multiple colliders.
                // Keep its best-scoring collider result.
                if (_candidateByTarget.TryGetValue(
                        candidate,
                        out CandidateInfo existing)) {

                    if (score > existing.Score)
                        _candidateByTarget[candidate] = candidateInfo;
                }
                else {
                    _candidateByTarget.Add(
                        candidate,
                        candidateInfo
                    );
                }
            }

            CandidateInfo bestCandidate = default;
            bool foundCandidate = false;

            float bestScore = float.NegativeInfinity;

            foreach (CandidateInfo candidate
                     in _candidateByTarget.Values) {

                _debugCandidates.Add(candidate);

                if (candidate.Score <= bestScore)
                    continue;

                bestScore = candidate.Score;
                bestCandidate = candidate;
                foundCandidate = true;
            }

            if (!foundCandidate) {
                lastCastResult = hitCount > 0
                    ? "Cast hit colliders, but no valid aligned combat target was found."
                    : "SphereCast missed.";

                // Like Mix and Jam, retain the previous target on a miss.
                CustomLogger.Log(
                    showDebug,
                    lastCastResult
                );

                return;
            }

            lastCastResult =
                $"Selected {bestCandidate.Target.TargetTransform.name}. " +
                $"Alignment: {bestCandidate.Alignment:F2}. " +
                $"Score: {bestCandidate.Score:F2}.";

            CustomLogger.Log(
                showDebug,
                lastCastResult
            );

            SetCurrentTarget(bestCandidate.Target);
        }

        private int GetSphereCastHits() {
            int hitCount = Physics.SphereCastNonAlloc(
                _lastCastOrigin,
                detectionRadius,
                _lastCastDirection,
                _castHits,
                detectionDistance,
                targetLayers,
                QueryTriggerInteraction.Collide
            );

            // Grow the buffer if the query fills it.
            while (hitCount >= _castHits.Length &&
                   _castHits.Length < 1024) {

                Array.Resize(
                    ref _castHits,
                    _castHits.Length * 2
                );

                hitCount = Physics.SphereCastNonAlloc(
                    _lastCastOrigin,
                    detectionRadius,
                    _lastCastDirection,
                    _castHits,
                    detectionDistance,
                    targetLayers,
                    QueryTriggerInteraction.Collide
                );
            }

            return hitCount;
        }

        private Vector3 GetWorldDirection(Vector2 input) {
            Vector3 forward = targetCamera.transform.forward;
            Vector3 right = targetCamera.transform.right;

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
            if (detectionOrigin != null)
                return detectionOrigin.position;

            return transform.position +
                   Vector3.up * detectionOriginHeight;
        }

        #endregion

        #region Target Data

        public bool TryGetCurrentTargetData(
            out CombatTargetData targetData
        ) {
            return TryGetTargetData(
                _currentTarget,
                out targetData
            );
        }

        public bool TryGetTargetData(
            ICombatTarget target,
            out CombatTargetData targetData
        ) {
            targetData = default;

            if (!IsValidTarget(target))
                return false;

            Transform targetTransform =
                target.TargetTransform;

            Transform targetPoint =
                GetTargetPoint(target);

            if (targetTransform == null ||
                targetPoint == null)
                return false;

            targetData = new CombatTargetData(
                target,
                targetTransform,
                targetPoint
            );

            return true;
        }

        #endregion

        #region Target Validation

        private bool IsValidTarget(ICombatTarget target) {
            if (!CombatTargetRegistry.IsValid(target))
                return false;

            return target.IsTargetable &&
                   target.TargetTransform != null &&
                   target.CanBeTargetedBy(transform);
        }

        private ICombatTarget FindCombatTarget(
            Collider targetCollider
        ) {
            if (targetCollider == null)
                return null;

            MonoBehaviour[] components =
                targetCollider.GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components) {
                if (component is ICombatTarget target)
                    return target;
            }

            return null;
        }

        private static Transform GetTargetPoint(
            ICombatTarget target
        ) {
            if (ReferenceEquals(target, null))
                return null;

            Transform targetTransform = target.TargetTransform;

            if (targetTransform == null)
                return null;

            return target.TargetPoint != null
                ? target.TargetPoint
                : targetTransform;
        }

        private void ValidateCurrentTarget() {
            if (ReferenceEquals(_currentTarget, null))
                return;

            // Do not clear targets merely because they leave
            // the camera viewport.
            if (!IsValidTarget(_currentTarget))
                SetCurrentTarget(null);
        }

        private void SetCurrentTarget(ICombatTarget target) {
            if (ReferenceEquals(_currentTarget, target))
                return;

            ICombatTarget previousTarget = _currentTarget;

            _currentTarget = target;

            currentTargetName = IsValidTarget(target)
                ? target.TargetTransform.name
                : "None";

            CustomLogger.Log(
                showDebug,
                target != null
                    ? $"Combat target changed to {currentTargetName}."
                    : "Combat target cleared."
            );

            EventBus<CombatTargetChangedEvent>.Raise(
                new CombatTargetChangedEvent(
                    this,
                    previousTarget,
                    target
                )
            );
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected() {
            if (!showGizmos)
                return;

            Vector3 origin = _hasCastDirection
                ? _lastCastOrigin
                : GetDetectionOrigin();

            Vector3 direction = _hasCastDirection
                ? _lastCastDirection
                : GetPreviewDirection();

            if (direction.sqrMagnitude < 0.0001f)
                return;

            Vector3 endpoint =
                origin + direction * detectionDistance;

            Vector3 side = Vector3.Cross(
                direction,
                Vector3.up
            ).normalized;

            if (side.sqrMagnitude < 0.0001f)
                side = Vector3.right;

            Vector3 up = Vector3.Cross(
                side,
                direction
            ).normalized;

            // Detection volume.
            Gizmos.color = new Color(1f, 0.7f, 0f, 1f);

            Gizmos.DrawWireSphere(
                origin,
                detectionRadius
            );

            Gizmos.DrawWireSphere(
                endpoint,
                detectionRadius
            );

            Gizmos.DrawLine(
                origin + side * detectionRadius,
                endpoint + side * detectionRadius
            );

            Gizmos.DrawLine(
                origin - side * detectionRadius,
                endpoint - side * detectionRadius
            );

            Gizmos.DrawLine(
                origin + up * detectionRadius,
                endpoint + up * detectionRadius
            );

            Gizmos.DrawLine(
                origin - up * detectionRadius,
                endpoint - up * detectionRadius
            );

            // Stick direction.
            Gizmos.color = Color.cyan;

            Vector3 arrowEnd =
                origin + direction * 1.5f;

            Gizmos.DrawLine(origin, arrowEnd);

            DrawArrowHead(
                arrowEnd,
                direction,
                0.3f
            );

            // Actual nearest collider hit.
            if (_lastHitCollider != null) {
                Gizmos.color = Color.red;

                Gizmos.DrawLine(
                    origin,
                    _lastHitPoint
                );

                Gizmos.DrawSphere(
                    _lastHitPoint,
                    0.12f
                );
            }

            // All valid combat candidates found in the cast.
            foreach (CandidateInfo candidate in _debugCandidates) {
                if (candidate.TargetPoint == null)
                    continue;

                bool isCurrent =
                    candidate.Target == _currentTarget;

                Gizmos.color = isCurrent
                    ? Color.green
                    : Color.yellow;

                Gizmos.DrawLine(
                    origin,
                    candidate.TargetPoint.position
                );

                Gizmos.DrawWireSphere(
                    candidate.TargetPoint.position,
                    0.2f
                );
            }

            // Current target, even when it wasn't hit by the latest cast.
            Transform currentPoint =
                GetTargetPoint(_currentTarget);

            if (currentPoint != null) {
                Gizmos.color = Color.magenta;

                Gizmos.DrawWireSphere(
                    currentPoint.position,
                    0.3f
                );
            }
        }

        private Vector3 GetPreviewDirection() {
            Camera cam = targetCamera != null
                ? targetCamera
                : Camera.main;

            if (cam == null)
                return transform.forward;

            Vector3 direction = cam.transform.forward;
            direction.y = 0f;

            return direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : transform.forward;
        }

        private static void DrawArrowHead(Vector3 position, Vector3 direction, float size) {
            Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;

            if (side.sqrMagnitude < 0.0001f)
                side = Vector3.right;

            Vector3 back = position - direction * size;

            Gizmos.DrawLine(position, back + side * size * 0.5f);
            Gizmos.DrawLine(position, back - side * size * 0.5f);
        }

        #endregion
    }
}
