using System;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Pathfinding.Algorithms;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Integration;
using Blackbox.Pathfinding.Requests;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>Per-tag rule configured on a <see cref="Seeker"/>: forbid the tag and/or add traversal cost.</summary>
    [Serializable]
    public struct TagRule {
        [Range(0, 255)] public int tag;
        public bool blocked;
        [Min(0)] public int penalty;
    }

    /// <summary>
    /// Submits path requests for one agent and exposes the result. It never moves anything: a movement
    /// component (or your own controller) reads <see cref="CurrentPath"/> and decides how to follow it.
    /// </summary>
    /// <remarks>
    /// Only the most recent request matters: starting a new path cancels the pending one, and results
    /// or cancellations belonging to older requests are ignored. <see cref="CurrentPath"/> keeps the
    /// last completed result while a new one is being calculated, so followers don't stall.
    /// The manager is taken from the override field, else from ServiceLocator.Global.
    /// </remarks>
    public class Seeker : MonoBehaviour {
        #region Inspector
        [Title("Seeker")]
        [Tooltip("Optional. When empty, the system registered in ServiceLocator.Global is used.")]
        [SerializeField] private PathfindingSystem systemOverride;

        [Tooltip("Higher values are solved first.")]
        [SerializeField] private int priority;

        [Tooltip("How far (in node spacings) a blocked or off-grid endpoint may be moved to a traversable node. 0 disables snapping.")]
        [SerializeField, Min(0f)] private float snapRadiusNodes = PathRequest.DefaultSnapRadiusNodes;

        [Tooltip("1 = optimal. 0 = Dijkstra. Above 1 = faster but the route may not be the cheapest.")]
        [SerializeField, Min(0f)] private float heuristicScale = 1f;

        [Tooltip("Stop searching after this many node expansions. 0 = unlimited.")]
        [SerializeField, Min(0)] private int maxExpandedNodes;

        [Tooltip("Tag rules for this agent. Empty means no restrictions.")]
        [SerializeField] private TagRule[] tagRules = Array.Empty<TagRule>();

        [Title("Debug")]
        [Tooltip("Draw the current path in the Scene view: start (green), end (red), requested positions that were snapped (yellow).")]
        [SerializeField] private bool drawPathGizmos = true;
        [SerializeField] private Color pathColor = new Color(0.2f, 0.8f, 1f, 1f);
        #endregion

        #region Private Fields
        private PathfindingSystem _system;
        private PathfindingFilter _filter;
        private AStarOptions _options;
        private RequestHandle _current;
        private Action<PathResult> _onResult;
        #endregion

        #region Public State
        /// <summary>The last completed result (success or failure); null until the first one arrives.</summary>
        public PathResult CurrentPath { get; private set; }

        /// <summary>True while a request is queued and its result has not arrived.</summary>
        public bool IsCalculating { get; private set; }

        /// <summary>True when a PathfindingSystem is available, so <see cref="StartPath(Vector3)"/> can succeed. Does not log.</summary>
        public bool CanSubmit => ResolveSystem();
        public PathfindingSystem ActiveSystem => ResolveSystem();

        /// <summary>Start position of the most recent request.</summary>
        public Vector3 LastRequestedStart { get; private set; }

        /// <summary>End position of the most recent request.</summary>
        public Vector3 LastRequestedEnd { get; private set; }

        /// <summary>Raised on the main thread when the latest request completes (including failures).</summary>
        public event Action<PathResult> PathCompleted;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            _onResult = OnResult;
            RefreshSettings();
        }

        private void OnValidate() => RefreshSettings();

        private void OnDisable() => Cancel();

        private void OnDrawGizmos() {
            if (!drawPathGizmos) return;
            PathResult path = CurrentPath;
            if (path == null || !path.IsSuccess || path.Waypoints.Count == 0) return;

            Gizmos.color = pathColor;
            for (int i = 0; i < path.Waypoints.Count; i++) {
                Gizmos.DrawSphere(path.Waypoints[i], 0.08f);
                if (i > 0) Gizmos.DrawLine(path.Waypoints[i - 1], path.Waypoints[i]);
            }

            Vector3 first = path.Waypoints[0];
            Vector3 last = path.Waypoints[path.Waypoints.Count - 1];
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(first, 0.3f);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(last, 0.3f);

            Gizmos.color = Color.yellow;
            if (path.StartSnapped) {
                Gizmos.DrawWireSphere(LastRequestedStart, 0.15f);
                Gizmos.DrawLine(LastRequestedStart, first);
            }

            if (path.EndSnapped) {
                Gizmos.DrawWireSphere(LastRequestedEnd, 0.15f);
                Gizmos.DrawLine(LastRequestedEnd, last);
            }
        }
        #endregion

        #region Public API
        /// <summary>Overrides which system this seeker submits to. Pass null to use ServiceLocator.</summary>
        public void SetSystem(PathfindingSystem newSystem) {
            Cancel();
            systemOverride = newSystem;
            _system = null;
        }

        /// <summary>Requests a path from this object's position to <paramref name="destination"/>.</summary>
        public bool StartPath(Vector3 destination) => StartPath(transform.position, destination);

        /// <summary>
        /// Requests a path between two world positions, cancelling any pending request first.
        /// Returns false (and logs) if no system is available.
        /// </summary>
        public bool StartPath(Vector3 start, Vector3 end) {
            PathfindingSystem target = ResolveSystem();
            if (!target) {
                CustomLogger.LogError(true, $"Seeker on '{name}' has no PathfindingSystem. Assign one or register it with the ServiceLocator.");
                return false;
            }

            Cancel();
            if (_onResult == null) _onResult = OnResult;
            if (_options == null) RefreshSettings();

            _current = target.Manager.Request(new PathRequest(start, end, priority, _filter, _options, snapRadiusNodes), _onResult);
            LastRequestedStart = start;
            LastRequestedEnd = end;
            IsCalculating = true;
            return true;
        }

        /// <summary>Cancels the pending request, if any. Keeps <see cref="CurrentPath"/>.</summary>
        public void Cancel() {
            if (IsCalculating && _system) _system.Manager.Cancel(_current);
            _current = default;
            IsCalculating = false;
        }

        /// <summary>Rebuilds the filter and search options from the inspector values (call after editing them from code).</summary>
        public void RefreshSettings() {
            _options = new AStarOptions {
                HeuristicScale = Mathf.Max(0f, heuristicScale),
                MaxExpandedNodes = Mathf.Max(0, maxExpandedNodes)
            };

            if (tagRules == null || tagRules.Length == 0) {
                _filter = null;
                return;
            }

            _filter = new PathfindingFilter();
            foreach (TagRule rule in tagRules) {
                byte tag = (byte)Mathf.Clamp(rule.tag, 0, 255);
                _filter.SetAllowed(tag, !rule.blocked);
                _filter.SetPenalty(tag, Mathf.Max(0, rule.penalty));
            }
        }
        #endregion

        #region Private API
        private PathfindingSystem ResolveSystem() {
            if (systemOverride) return _system = systemOverride;
            if (_system) return _system;
            ServiceLocator.Global.TryGet(out _system);
            return _system;
        }

        private void OnResult(PathResult result) {
            if (!_current.IsValid || result.RequestId != _current.Id) return; // stale or cancelled request

            IsCalculating = false;
            CurrentPath = result;
            PathCompleted?.Invoke(result);
        }
        #endregion
    }
}