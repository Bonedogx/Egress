using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Pathfinding.Requests {
    /// <summary>
    /// Immutable result of a path calculation. On failure <see cref="NodeIds"/> is empty and
    /// <see cref="Status"/> / <see cref="FailureDetail"/> explain why.
    /// </summary>
    public sealed class PathResult {
        /// <summary>Ordered node ids from start to end (inclusive). Empty unless successful.</summary>
        public IReadOnlyList<int> NodeIds { get; }

        public PathStatus Status { get; }

        /// <summary>
        /// Sum of step costs, node penalties and tag penalties for every node entered after the
        /// start. 0 for failures and for start == end.
        /// </summary>
        public long TotalCost { get; }

        /// <summary>Human-readable explanation for failures; null on success.</summary>
        public string FailureDetail { get; }

        /// <summary>How many nodes the search expanded (diagnostic).</summary>
        public int NodesExpanded { get; }

        public bool IsSuccess => Status == PathStatus.Success;

        /// <summary>
        /// World-space node positions along the route, parallel to <see cref="NodeIds"/>. Filled in by
        /// the request layer; empty for results straight from <c>AStarSearch</c> and for failures.
        /// </summary>
        public IReadOnlyList<Vector3> Waypoints { get; }

        /// <summary>True if the start position was moved to the nearest traversable node.</summary>
        public bool StartSnapped { get; }

        /// <summary>True if the end position was moved to the nearest traversable node.</summary>
        public bool EndSnapped { get; }

        /// <summary>Id of the request that produced this result (see RequestHandle); 0 when not from a manager.</summary>
        public int RequestId { get; }

        private PathResult(PathStatus status, IReadOnlyList<int> nodeIds, long totalCost, string detail, int expanded,
            IReadOnlyList<Vector3> waypoints = null, bool startSnapped = false, bool endSnapped = false, int requestId = 0) {
            Status = status;
            NodeIds = nodeIds;
            TotalCost = totalCost;
            FailureDetail = detail;
            NodesExpanded = expanded;
            Waypoints = waypoints ?? Array.Empty<Vector3>();
            StartSnapped = startSnapped;
            EndSnapped = endSnapped;
            RequestId = requestId;
        }

        /// <summary>Returns a copy of this result tagged with a request id.</summary>
        public PathResult WithRequestId(int requestId) =>
            new PathResult(Status, NodeIds, TotalCost, FailureDetail, NodesExpanded, Waypoints, StartSnapped, EndSnapped, requestId);

        /// <summary>Returns a copy of this result with waypoints and endpoint-snap flags attached.</summary>
        /// <exception cref="ArgumentException">Waypoint count does not match the node count.</exception>
        public PathResult WithRouteDetails(IReadOnlyList<Vector3> waypoints, bool startSnapped, bool endSnapped) {
            if (waypoints == null || waypoints.Count != NodeIds.Count)
                throw new ArgumentException("Waypoints must be parallel to the node ids.", nameof(waypoints));
            return new PathResult(Status, NodeIds, TotalCost, FailureDetail, NodesExpanded, waypoints, startSnapped, endSnapped, RequestId);
        }

        public static PathResult Success(IReadOnlyList<int> nodeIds, long totalCost, int nodesExpanded) {
            if (nodeIds == null || nodeIds.Count == 0)
                throw new ArgumentException("A successful path needs at least one node.", nameof(nodeIds));
            return new PathResult(PathStatus.Success, nodeIds, totalCost, null, nodesExpanded);
        }

        /// <exception cref="ArgumentException">Status is <see cref="PathStatus.Success"/>.</exception>
        public static PathResult Failure(PathStatus status, string detail, int nodesExpanded = 0) {
            if (status == PathStatus.Success)
                throw new ArgumentException("Use Success() for successful results.", nameof(status));
            return new PathResult(status, Array.Empty<int>(), 0, detail, nodesExpanded);
        }
    }
}