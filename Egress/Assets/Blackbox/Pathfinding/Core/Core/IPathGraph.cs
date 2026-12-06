using System;
using Blackbox.Pathfinding.Core.Core;

namespace Blackbox.Pathfinding.Core {
    /// <summary>
    /// The minimum a graph must offer for <c>AStarSearch</c> to run over it. Nodes are
    /// identified by dense integer ids in <c>[0, NodeCount)</c>. This is the extension point
    /// for future graph types (point, navmesh, hex).
    /// </summary>
    public interface IPathGraph {
        int NodeCount { get; }

        /// <summary>Upper bound on the neighbours any single node can report. Sizes the search's buffer.</summary>
        int MaxNeighbors { get; }

        bool IsWalkable(int node);

        /// <summary>Extra cost (&gt;= 0) charged when a path enters this node.</summary>
        int GetPenalty(int node);

        /// <summary>Traversal category used by <see cref="PathfindingFilter"/>.</summary>
        byte GetTag(int node);

        /// <summary>
        /// Writes the node's outgoing edges into <paramref name="buffer"/> and returns how many.
        /// Implementations need not exclude unwalkable targets; the search checks walkability
        /// itself.
        /// </summary>
        int GetNeighbors(int node, Span<Neighbor> buffer);

        /// <summary>
        /// Heuristic estimate of the cheapest cost from <paramref name="from"/> to
        /// <paramref name="to"/>. For optimal paths it must never exceed the true cost.
        /// </summary>
        int EstimateCost(int from, int to);
    }
}