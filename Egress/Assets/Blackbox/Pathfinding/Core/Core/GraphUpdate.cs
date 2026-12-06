using System;
using UnityEngine;

namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>What a <see cref="GraphUpdate"/> does.</summary>
    public enum GraphUpdateKind {
        /// <summary>Does nothing. This is what <c>default(GraphUpdate)</c> is, so an uninitialised update is harmless.</summary>
        None = 0,
        /// <summary>Makes every node under the region untraversable until the blocker is removed.</summary>
        AddBlocker,
        /// <summary>Removes a blocker previously added with <see cref="AddBlocker"/>.</summary>
        RemoveBlocker,
        /// <summary>Sets the extra traversal cost of every node under the region.</summary>
        SetPenalty,
        /// <summary>Sets the traversal tag of every node under the region.</summary>
        SetTag
    }

    /// <summary>
    /// A runtime edit to a graph's navigation data. Immutable; create one with the static factories and hand it to
    /// <see cref="IUpdatableGraph.Apply"/>. Regions are world-space bounds; how they map onto nodes is up to the
    /// graph (a grid ignores height and covers every cell the bounds overlap).
    /// </summary>
    public readonly struct GraphUpdate {
        public GraphUpdateKind Kind { get; }

        /// <summary>World-space region for AddBlocker, SetPenalty and SetTag.</summary>
        public Bounds Region { get; }

        /// <summary>The blocker to remove, for RemoveBlocker.</summary>
        public BlockerHandle Blocker { get; }

        /// <summary>The penalty to set, for SetPenalty.</summary>
        public int Penalty { get; }

        /// <summary>The tag to set, for SetTag.</summary>
        public byte Tag { get; }

        private GraphUpdate(GraphUpdateKind kind, Bounds region, BlockerHandle blocker, int penalty, byte tag) {
            Kind = kind;
            Region = region;
            Blocker = blocker;
            Penalty = penalty;
            Tag = tag;
        }

        /// <summary>
        /// Blocks every node under <paramref name="region"/>. Blockers are reference counted: a node stays blocked
        /// until every blocker covering it has been removed, and a rescan does not erase them. The result carries
        /// the <see cref="BlockerHandle"/> to remove it with.
        /// </summary>
        public static GraphUpdate AddBlocker(Bounds region) =>
            new GraphUpdate(GraphUpdateKind.AddBlocker, region, default, 0, 0);

        /// <summary>Removes a blocker. Unknown, already-removed and default handles are ignored.</summary>
        public static GraphUpdate RemoveBlocker(BlockerHandle blocker) =>
            new GraphUpdate(GraphUpdateKind.RemoveBlocker, default, blocker, 0, 0);

        /// <summary>Sets the extra traversal cost of every node under <paramref name="region"/>.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Penalty is negative (negative costs break A*).</exception>
        public static GraphUpdate SetPenalty(Bounds region, int penalty) {
            if (penalty < 0) throw new ArgumentOutOfRangeException(nameof(penalty), penalty, "Penalty must be >= 0.");
            return new GraphUpdate(GraphUpdateKind.SetPenalty, region, default, penalty, 0);
        }

        /// <summary>Sets the traversal tag of every node under <paramref name="region"/>.</summary>
        public static GraphUpdate SetTag(Bounds region, byte tag) =>
            new GraphUpdate(GraphUpdateKind.SetTag, region, default, 0, tag);
    }
}