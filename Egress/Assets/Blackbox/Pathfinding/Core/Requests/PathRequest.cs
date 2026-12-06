using System;
using Blackbox.Pathfinding.Algorithms;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using UnityEngine;

namespace Blackbox.Pathfinding.Requests {
    /// <summary>
    /// A world-space route request. The <see cref="Filter"/> and <see cref="Options"/> objects are
    /// referenced, not copied: do not mutate them while the request is pending.
    /// </summary>
    public sealed class PathRequest {
        /// <summary>Default snap radius, in multiples of the graph's node spacing.</summary>
        public const float DefaultSnapRadiusNodes = 2f;

        public Vector3 Start { get; }
        public Vector3 End { get; }

        /// <summary>Higher values are solved first; equal priorities are solved in submission order.</summary>
        public int Priority { get; }

        /// <summary>Optional per-agent tag rules; null means unrestricted.</summary>
        public PathfindingFilter Filter { get; }

        /// <summary>Optional search tuning; null means defaults.</summary>
        public AStarOptions Options { get; }

        /// <summary>
        /// How far (in node spacings) an endpoint may be moved to reach a traversable node when it
        /// is blocked or outside the graph. 0 disables snapping.
        /// </summary>
        public float SnapRadiusNodes { get; }

        /// <exception cref="ArgumentOutOfRangeException">Snap radius is negative or not finite.</exception>
        public PathRequest(Vector3 start, Vector3 end, int priority = 0, PathfindingFilter filter = null,
            AStarOptions options = null, float snapRadiusNodes = DefaultSnapRadiusNodes) {
            if (!(snapRadiusNodes >= 0f) || float.IsInfinity(snapRadiusNodes))
                throw new ArgumentOutOfRangeException(nameof(snapRadiusNodes), snapRadiusNodes,
                    "Snap radius must be a finite number >= 0.");

            Start = start;
            End = end;
            Priority = priority;
            Filter = filter;
            Options = options;
            SnapRadiusNodes = snapRadiusNodes;
        }
    }
}