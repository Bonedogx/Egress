using System;

namespace Blackbox.Pathfinding.Algorithms {
    /// <summary>Optional tuning for <see cref="AStarSearch"/>. Passing null uses the defaults.</summary>
    public sealed class AStarOptions {
        private float heuristicScale = 1f;
        private int maxExpandedNodes;

        /// <summary>
        /// Multiplier on the graph's heuristic. 1 (default) keeps results optimal when the heuristic
        /// is admissible. 0 turns the search into Dijkstra (optimal, explores more). Values above
        /// 1 make the search greedier and faster but the route may NOT be the cheapest
        /// (non-admissible); the returned route is still valid and connected.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Negative or non-finite.</exception>
        public float HeuristicScale {
            get => heuristicScale;
            set {
                if (!(value >= 0f) || float.IsInfinity(value))
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Heuristic scale must be a finite number >= 0.");
                heuristicScale = value;
            }
        }

        /// <summary>
        /// Stops with <c>SearchLimitReached</c> after this many node expansions. 0 (default) means unlimited.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Negative.</exception>
        public int MaxExpandedNodes {
            get => maxExpandedNodes;
            set {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), value, "Limit must be >= 0.");
                maxExpandedNodes = value;
            }
        }
    }
}