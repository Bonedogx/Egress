namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>
    /// A spatial graph that can be edited at runtime. This is the extension point for dynamic obstacles and
    /// temporary restrictions: the framework talks to this interface, so a future graph type only has to
    /// implement <see cref="Apply"/> to take part.
    /// </summary>
    public interface IUpdatableGraph : ISpatialGraph {
        /// <summary>
        /// Applies the update immediately and reports what changed. Implementations must leave the graph fully
        /// consistent when this returns (connections included). Main thread only.
        /// </summary>
        GraphUpdateResult Apply(in GraphUpdate update);
    }
}