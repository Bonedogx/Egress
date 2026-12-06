using System;

namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>
    /// Per-agent traversal rules keyed by node tag: which tags may be entered and what extra
    /// cost each tag adds. Pass <c>null</c> to a search for "no restrictions".
    /// </summary>
    public sealed class PathfindingFilter {
        private readonly bool[] blocked = new bool[256];
        private readonly int[] penalties = new int[256];

        public bool IsAllowed(byte tag) => !blocked[tag];

        public int GetPenalty(byte tag) => penalties[tag];

        /// <summary>Allows or forbids entering nodes with <paramref name="tag"/>. Returns this for chaining.</summary>
        public PathfindingFilter SetAllowed(byte tag, bool allowed) {
            blocked[tag] = !allowed;
            return this;
        }

        /// <summary>Sets the extra cost of entering nodes with <paramref name="tag"/>. Returns this for chaining.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Penalty is negative.</exception>
        public PathfindingFilter SetPenalty(byte tag, int penalty) {
            if (penalty < 0) throw new ArgumentOutOfRangeException(nameof(penalty), penalty, "Penalty must be >= 0.");
            penalties[tag] = penalty;
            return this;
        }
    }
}