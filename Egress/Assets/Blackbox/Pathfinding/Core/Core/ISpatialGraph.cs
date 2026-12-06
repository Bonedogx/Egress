using Blackbox.Pathfinding.Core.Core;
using UnityEngine;

namespace Blackbox.Pathfinding.Core {
    /// <summary>
    /// A path graph whose nodes have positions in world space, so world-space requests can be
    /// mapped onto nodes and routes converted back into waypoints.
    /// </summary>
    public interface ISpatialGraph : IPathGraph {
        /// <summary>Typical distance between neighboring nodes. Snap radii are expressed in multiples of this.</summary>
        float NodeSpacing { get; }

        /// <summary>World position of a node.</summary>
        Vector3 GetNodePosition(int node);

        /// <summary>
        /// Finds the node that contains <paramref name="position"/>, regardless of walkability.
        /// Returns false when the position is outside the graph or not finite.
        /// </summary>
        bool TryGetNode(Vector3 position, out int node);

        /// <summary>
        /// Finds the closest node to <paramref name="position"/> within <paramref name="maxDistance"/>
        /// (world units) that is walkable and allowed by <paramref name="filter"/> (may be null).
        /// The position itself may lie outside the graph. Ties are broken by the lowest node id.
        /// </summary>
        bool TryFindNearestTraversableNode(Vector3 position, float maxDistance, PathfindingFilter filter, out int node);
    }
}