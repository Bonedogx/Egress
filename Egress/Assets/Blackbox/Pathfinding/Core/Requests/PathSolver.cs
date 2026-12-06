using System;
using Blackbox.Pathfinding.Algorithms;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using UnityEngine;

namespace Blackbox.Pathfinding.Requests {
    /// <summary>
    /// Turns a world-space <see cref="PathRequest"/> into a <see cref="PathResult"/>: maps the
    /// endpoints to nodes (snapping if allowed), runs A*, and converts the route to waypoints.
    /// Synchronous and not thread-safe (it owns one reusable <see cref="AStarSearch"/>).
    /// </summary>
    /// <remarks>
    /// Endpoint resolution: a point inside the graph on a traversable node maps to that node. Otherwise,
    /// if <see cref="PathRequest.SnapRadiusNodes"/> &gt; 0, the nearest traversable node within that
    /// radius is used and the result reports the snap. If none exists the request fails with
    /// StartBlocked/EndBlocked (point inside the graph but blocked) or InvalidStart/InvalidEnd
    /// (point outside the graph or not finite). Waypoints are node positions; they are not smoothed
    /// and do not include the original (unsnapped) request positions.
    /// </remarks>
    public sealed class PathSolver {
        private readonly AStarSearch search = new AStarSearch();

        /// <exception cref="ArgumentNullException">Graph or request is null.</exception>
        public PathResult Solve(ISpatialGraph graph, PathRequest request) {
            if (graph == null) throw new ArgumentNullException(nameof(graph));
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (!Resolve(graph, request, request.Start, true, out int startNode, out bool startSnapped, out PathResult failure))
                return failure;
            if (!Resolve(graph, request, request.End, false, out int endNode, out bool endSnapped, out failure))
                return failure;

            PathResult result = search.FindPath(graph, startNode, endNode, request.Filter, request.Options);
            if (!result.IsSuccess) return result;

            var waypoints = new Vector3[result.NodeIds.Count];
            for (int i = 0; i < waypoints.Length; i++) waypoints[i] = graph.GetNodePosition(result.NodeIds[i]);
            return result.WithRouteDetails(waypoints, startSnapped, endSnapped);
        }

        private static bool Resolve(ISpatialGraph graph, PathRequest request, Vector3 position, bool isStart,
            out int node, out bool snapped, out PathResult failure) {
            PathfindingFilter filter = request.Filter;
            snapped = false;
            failure = null;

            bool inside = graph.TryGetNode(position, out node);
            if (inside && Traversable(graph, filter, node)) return true;

            float radius = request.SnapRadiusNodes * graph.NodeSpacing;
            if (radius > 0f && graph.TryFindNearestTraversableNode(position, radius, filter, out node)) {
                snapped = true;
                return true;
            }

            string which = isStart ? "Start" : "End";
            if (inside) {
                failure = PathResult.Failure(isStart ? PathStatus.StartBlocked : PathStatus.EndBlocked,
                    $"{which} position {position} is on a blocked node and no traversable node is within the snap radius.");
            } else {
                failure = PathResult.Failure(isStart ? PathStatus.InvalidStart : PathStatus.InvalidEnd,
                    $"{which} position {position} is outside the graph (or not finite) and no traversable node is within the snap radius.");
            }

            node = -1;
            return false;
        }

        private static bool Traversable(IPathGraph graph, PathfindingFilter filter, int node) =>
            graph.IsWalkable(node) && (filter == null || filter.IsAllowed(graph.GetTag(node)));
    }
}