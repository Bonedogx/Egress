namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>A directed edge to a neighboring node with its base traversal cost.</summary>
    public readonly struct Neighbor {
        public readonly int Node;

        /// <summary>Base cost of the step (before node penalties and tag penalties). Must be &gt;= 0.</summary>
        public readonly int Cost;

        public Neighbor(int node, int cost) {
            Node = node;
            Cost = cost;
        }
    }
}