namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>
    /// Plain data describing one navigable cell. Holds no scene references, so a graph can be
    /// built, tested and searched without any Unity objects.
    /// </summary>
    /// <remarks>
    /// <c>default(GraphNode)</c> is deliberately unwalkable: a node must be explicitly marked
    /// walkable, which is the safe failure mode for uninitialised data.
    /// </remarks>
    public struct GraphNode {
        /// <summary>Whether agents may stand on / path through this node.</summary>
        public bool Walkable;

        /// <summary>
        /// Height of the node centre in the grid's local Y axis. For an unrotated grid this
        /// is the offset from the grid origin's Y. Set by the scanner, ignored by path costs.
        /// </summary>
        public float Height;

        /// <summary>Extra traversal cost added when entering this node. Must be &gt;= 0.</summary>
        public int Penalty;

        /// <summary>Traversal category used for agent filtering and per-tag penalties.</summary>
        public byte Tag;

        /// <summary>
        /// Derived data: bit i set means the neighbour in direction is connected (see
        /// GridDirections). Owned by the graph and rebuilt by RecalculateConnections; values
        /// written through SetNode are ignored.
        /// </summary>
        public byte ConnectionMask;

        /// <summary>
        /// Derived data: how many runtime blockers currently cover this node. Owned by the graph (changed only
        /// through graph updates) and kept apart from <see cref="Walkable"/> so overlapping blockers can be removed
        /// independently and a rescan cannot erase them. Values written through SetNode are ignored.
        /// </summary>
        public int BlockerCount;

        /// <summary>True when agents may enter: scanned as walkable and not covered by any blocker.</summary>
        public bool IsTraversable => Walkable && BlockerCount == 0;
    }
}