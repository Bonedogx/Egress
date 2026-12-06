using UnityEngine;

namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>
    /// What a graph update changed. Consumers use it to decide who needs a new path: only agents whose route
    /// passes through <see cref="ChangedBounds"/> (grown by one node, since a changed node also changes the
    /// connections of its neighbours), and only if <see cref="MadeWorse"/> is set.
    /// </summary>
    public readonly struct GraphUpdateResult {
        /// <summary>The update changed nothing (empty or off-graph region, unknown handle, same value written).</summary>
        public static GraphUpdateResult None => default;

        /// <summary>How many nodes had their own data changed.</summary>
        public int NodesChanged { get; }

        /// <summary>World-space bounds of the nodes that changed. Not grown by the one-node border. Meaningless when nothing changed.</summary>
        public Bounds ChangedBounds { get; }

        /// <summary>
        /// Something became untraversable, costlier or re-tagged, so a route through the region may no longer be
        /// valid or cheapest. A re-tag counts because whether it hurts depends on the agent's filter.
        /// </summary>
        public bool MadeWorse { get; }

        /// <summary>
        /// Something became traversable, cheaper or re-tagged, so a better route may now exist. Existing routes
        /// stay valid.
        /// </summary>
        public bool MadeBetter { get; }

        /// <summary>For AddBlocker: the handle to remove it with. Not valid for other updates or when nothing was covered.</summary>
        public BlockerHandle Blocker { get; }

        public bool Changed => NodesChanged > 0;

        public GraphUpdateResult(int nodesChanged, Bounds changedBounds, bool madeWorse, bool madeBetter,
            BlockerHandle blocker = default) {
            NodesChanged = nodesChanged;
            ChangedBounds = changedBounds;
            MadeWorse = madeWorse;
            MadeBetter = madeBetter;
            Blocker = blocker;
        }
    }
}