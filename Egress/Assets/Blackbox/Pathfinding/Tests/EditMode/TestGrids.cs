using System;
using System.Collections.Generic;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;

namespace Blackbox.Pathfinding.Tests.EditMode {
    /// <summary>Builds small grids from ASCII art so test cases stay readable.</summary>
    internal static class TestGrids {
        internal readonly struct Layout {
            public readonly GridGraph Graph;
            public readonly int Start;
            public readonly int Goal;

            public Layout(GridGraph graph, int start, int goal) {
                Graph = graph;
                Start = start;
                Goal = goal;
            }
        }

        /// <summary>
        /// Rows are listed from z = 0 downwards; columns are x. '.' open, '#' blocked, 'S' start,
        /// 'G' goal, '1'-'9' open with penalty digit * 1000.
        /// </summary>
        internal static Layout Parse(string[] rows, GridConnectivity connectivity = GridConnectivity.EightWay,
            bool cornerCutting = false) {
            int depth = rows.Length;
            int width = rows[0].Length;
            var graph = new GridGraph(new GridSettings(width, depth, 1f, connectivity: connectivity,
                allowCornerCutting: cornerCutting));
            int start = -1, goal = -1;

            for (int z = 0; z < depth; z++) {
                for (int x = 0; x < width; x++) {
                    int index = graph.ToIndex(new GridCoord(x, z));
                    char c = rows[z][x];
                    if (c == '#') graph.SetWalkable(index, false);
                    else if (c == 'S') start = index;
                    else if (c == 'G') goal = index;
                    else if (c >= '1' && c <= '9') graph.SetNode(index, new GraphNode { Walkable = true, Penalty = (c - '0') * 1000 });
                }
            }

            graph.RecalculateConnections();
            return new Layout(graph, start, goal);
        }

        internal static GridGraph Open(int width, int depth, GridConnectivity connectivity = GridConnectivity.EightWay,
            bool cornerCutting = false) =>
            new GridGraph(new GridSettings(width, depth, 1f, connectivity: connectivity, allowCornerCutting: cornerCutting));

        internal static int At(GridGraph g, int x, int z) => g.ToIndex(new GridCoord(x, z));

        /// <summary>
        /// Independently recomputes a path's cost from the graph (steps + penalties) and checks it
        /// is connected and walkable. Returns the cost, or -1 if the path is invalid.
        /// </summary>
        internal static long ValidatePathCost(IPathGraph graph, IReadOnlyList<int> path, PathfindingFilter filter = null) {
            if (path.Count == 0) return -1;
            if (!graph.IsWalkable(path[0])) return -1;

            long total = 0;
            var buffer = new Neighbor[Math.Max(1, graph.MaxNeighbors)];
            for (int i = 1; i < path.Count; i++) {
                int count = graph.GetNeighbors(path[i - 1], buffer);
                bool found = false;
                for (int k = 0; k < count; k++) {
                    if (buffer[k].Node != path[i]) continue;
                    found = true;
                    if (!graph.IsWalkable(path[i])) return -1;
                    total += buffer[k].Cost + graph.GetPenalty(path[i]);
                    if (filter != null) total += filter.GetPenalty(graph.GetTag(path[i]));
                    break;
                }

                if (!found) return -1;
            }

            return total;
        }

        /// <summary>Brute-force O(n^2) Dijkstra used as an oracle. Returns -1 when unreachable.</summary>
        internal static long OracleCost(IPathGraph graph, int start, int goal, PathfindingFilter filter = null) {
            int n = graph.NodeCount;
            var dist = new long[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++) dist[i] = long.MaxValue;
            dist[start] = 0;
            var buffer = new Neighbor[Math.Max(1, graph.MaxNeighbors)];

            while (true) {
                int u = -1;
                for (int i = 0; i < n; i++) if (!done[i] && dist[i] != long.MaxValue && (u == -1 || dist[i] < dist[u])) u = i;
                if (u == -1) break;
                done[u] = true;
                if (u == goal) return dist[u];

                int count = graph.GetNeighbors(u, buffer);
                for (int k = 0; k < count; k++) {
                    int v = buffer[k].Node;
                    if (!graph.IsWalkable(v)) continue;
                    if (filter != null && !filter.IsAllowed(graph.GetTag(v))) continue;
                    long step = buffer[k].Cost + graph.GetPenalty(v) + (filter?.GetPenalty(graph.GetTag(v)) ?? 0);
                    if (dist[u] + step < dist[v]) dist[v] = dist[u] + step;
                }
            }

            return -1;
        }
    }
}