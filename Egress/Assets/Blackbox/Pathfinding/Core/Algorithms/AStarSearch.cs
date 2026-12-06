using System;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Requests;

namespace Blackbox.Pathfinding.Algorithms {
    /// <summary>
    /// Reusable A* searcher over any <see cref="IPathGraph"/>. Not thread-safe: use one instance
    /// per thread. Reuse the same instance for many searches to avoid per-search allocation.
    /// </summary>
    /// <remarks>
    /// Algorithm notes:
    /// <list type="bullet">
    /// <item>Costs are integers held in <c>long</c> so large penalties cannot overflow. The cost of
    /// entering node M from N is <c>edge.Cost + graph penalty(M) + filter penalty(tag(M))</c>; the
    /// start node's own penalty is never charged.</item>
    /// <item>Open set is a binary heap with lazy deletion: when a cheaper route to a node is found a
    /// new entry is pushed and the older one is skipped on pop because its G no longer matches.
    /// Nodes may be re-expanded if a cheaper route appears later, which only happens with
    /// inconsistent heuristics (e.g. <see cref="AStarOptions.HeuristicScale"/> &gt; 1).</item>
    /// <item>Per-node scratch data (G cost, parent) is valid only when its stamp equals the current
    /// search id, so nothing is cleared between searches and no state can leak from a previous
    /// one.</item>
    /// <item>The search checks walkability and the filter itself for every node it enters, so a
    /// graph with stale connection data can never route through an unwalkable node.</item>
    /// <item>Terminates when the goal is popped from the open set (optimal for an admissible,
    /// consistent heuristic), when the open set empties (NoPath), or at the expansion limit.</item>
    /// </list>
    /// </remarks>
    public sealed class AStarSearch {
        private readonly BinaryHeapOpenSet open = new BinaryHeapOpenSet();
        private long[] gCost = Array.Empty<long>();
        private int[] parent = Array.Empty<int>();
        private int[] stamp = Array.Empty<int>();
        private Neighbor[] neighborBuffer = new Neighbor[8];
        private int searchId;

        /// <summary>Finds the cheapest route between two node ids.</summary>
        /// <param name="graph">Graph to search.</param>
        /// <param name="startNode">Start node id.</param>
        /// <param name="endNode">Destination node id.</param>
        /// <param name="filter">Optional tag rules; null means no restrictions.</param>
        /// <param name="options">Optional tuning; null means defaults.</param>
        /// <returns>A result with an explicit status; never throws for bad endpoints.</returns>
        /// <exception cref="ArgumentNullException">Graph is null.</exception>
        /// <exception cref="InvalidOperationException">The graph reported an invalid neighbour id or a negative cost.</exception>
        public PathResult FindPath(IPathGraph graph, int startNode, int endNode,
            PathfindingFilter filter = null, AStarOptions options = null) {
            if (graph == null) throw new ArgumentNullException(nameof(graph));

            int nodeCount = graph.NodeCount;
            if ((uint)startNode >= (uint)nodeCount)
                return PathResult.Failure(PathStatus.InvalidStart, $"Start node {startNode} is outside [0, {nodeCount}).");
            if ((uint)endNode >= (uint)nodeCount)
                return PathResult.Failure(PathStatus.InvalidEnd, $"End node {endNode} is outside [0, {nodeCount}).");
            if (!Traversable(graph, filter, startNode))
                return PathResult.Failure(PathStatus.StartBlocked, $"Start node {startNode} is unwalkable or its tag is forbidden.");
            if (!Traversable(graph, filter, endNode))
                return PathResult.Failure(PathStatus.EndBlocked, $"End node {endNode} is unwalkable or its tag is forbidden.");

            if (startNode == endNode) return PathResult.Success(new[] { startNode }, 0, 0);

            double scale = options?.HeuristicScale ?? 1f;
            int maxExpanded = options?.MaxExpandedNodes ?? 0;

            PrepareScratch(nodeCount, graph.MaxNeighbors);
            open.Clear();

            stamp[startNode] = searchId;
            gCost[startNode] = 0;
            parent[startNode] = -1;
            open.Push(new OpenEntry(startNode, 0, Heuristic(graph, startNode, endNode, scale)));

            int expanded = 0;
            while (open.TryPop(out OpenEntry entry)) {
                int node = entry.Node;
                if (entry.G != gCost[node]) continue; // superseded by a cheaper entry

                if (node == endNode) return PathResult.Success(Reconstruct(endNode), gCost[endNode], expanded);

                if (maxExpanded > 0 && expanded >= maxExpanded) {
                    return PathResult.Failure(PathStatus.SearchLimitReached,
                        $"Stopped after expanding {expanded} nodes (limit {maxExpanded}).", expanded);
                }

                expanded++;
                int count = graph.GetNeighbors(node, neighborBuffer);
                for (int i = 0; i < count; i++) {
                    Neighbor link = neighborBuffer[i];
                    int next = link.Node;

                    if ((uint)next >= (uint)nodeCount)
                        throw new InvalidOperationException($"Graph returned neighbour id {next} outside [0, {nodeCount}).");
                    if (link.Cost < 0)
                        throw new InvalidOperationException($"Graph returned negative edge cost {link.Cost}; A* requires costs >= 0.");
                    if (!Traversable(graph, filter, next)) continue;

                    long step = (long)link.Cost + graph.GetPenalty(next);
                    if (filter != null) step += filter.GetPenalty(graph.GetTag(next));

                    long candidate = gCost[node] + step;
                    if (stamp[next] == searchId && candidate >= gCost[next]) continue;

                    stamp[next] = searchId;
                    gCost[next] = candidate;
                    parent[next] = node;
                    open.Push(new OpenEntry(next, candidate, Heuristic(graph, next, endNode, scale)));
                }
            }

            return PathResult.Failure(PathStatus.NoPath,
                $"No route from node {startNode} to node {endNode}.", expanded);
        }

        private static bool Traversable(IPathGraph graph, PathfindingFilter filter, int node) =>
            graph.IsWalkable(node) && (filter == null || filter.IsAllowed(graph.GetTag(node)));

        private static long Heuristic(IPathGraph graph, int from, int to, double scale) {
            int estimate = graph.EstimateCost(from, to);
            return estimate <= 0 ? 0 : (long)(estimate * scale);
        }

        private void PrepareScratch(int nodeCount, int maxNeighbors) {
            if (gCost.Length < nodeCount) {
                gCost = new long[nodeCount];
                parent = new int[nodeCount];
                stamp = new int[nodeCount]; // fresh array: all zero, which never equals a live search id
            }

            int needed = Math.Max(1, maxNeighbors);
            if (neighborBuffer.Length < needed) neighborBuffer = new Neighbor[needed];

            if (searchId >= int.MaxValue - 1) {
                Array.Clear(stamp, 0, stamp.Length);
                searchId = 0;
            }

            searchId++;
        }

        private int[] Reconstruct(int endNode) {
            int length = 0;
            for (int n = endNode; n != -1; n = parent[n]) length++;

            var path = new int[length];
            int index = length - 1;
            for (int n = endNode; n != -1; n = parent[n]) path[index--] = n;
            return path;
        }
    }
}