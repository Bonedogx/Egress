using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>
    /// Tracks progress along a list of waypoints. Pure C# and independent of any movement code, so any
    /// custom controller can use it: feed it the agent's position each frame, read the next target, the
    /// desired direction and the remaining distance, and move however you like.
    /// </summary>
    /// <remarks>
    /// Positions are compared directly in 3D, so pass the same reference point you want to reach the
    /// waypoints with (for example the agent's feet if waypoints are ground positions).
    /// </remarks>
    public sealed class PathCursor {
        private IReadOnlyList<Vector3> waypoints;
        private int index;

        /// <summary>True once a non-empty path has been assigned (stays true after arrival).</summary>
        public bool HasPath => waypoints != null && waypoints.Count > 0;

        /// <summary>True when every waypoint has been reached.</summary>
        public bool HasArrived => HasPath && index >= waypoints.Count;

        /// <summary>Index of the waypoint currently being approached (equals the count after arrival).</summary>
        public int CurrentIndex => index;

        public int WaypointCount => waypoints?.Count ?? 0;

        /// <summary>
        /// Starts following a new path. The path is referenced, not copied. If the agent is already
        /// closer to the second waypoint than the first waypoint is, the first one is skipped, so a
        /// repath does not send the agent back to where it started. A null or empty path clears the cursor.
        /// </summary>
        public void Reset(IReadOnlyList<Vector3> path, Vector3 position) {
            if (path == null || path.Count == 0) {
                Clear();
                return;
            }

            waypoints = path;
            index = 0;
            if (path.Count > 1 && (position - path[1]).sqrMagnitude < (path[0] - path[1]).sqrMagnitude) index = 1;
        }

        public void Clear() {
            waypoints = null;
            index = 0;
        }

        /// <summary>The waypoint being approached, or false when there is no path or it has been completed.</summary>
        public bool TryGetTarget(out Vector3 target) {
            if (HasPath && index < waypoints.Count) {
                target = waypoints[index];
                return true;
            }

            target = default;
            return false;
        }

        /// <summary>
        /// Moves on to the next waypoint(s) while the position is within <paramref name="tolerance"/> of the
        /// current one. Returns true if at least one waypoint was passed.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Tolerance is negative or NaN.</exception>
        public bool Advance(Vector3 position, float tolerance) {
            if (!(tolerance >= 0f))
                throw new ArgumentOutOfRangeException(nameof(tolerance), tolerance, "Tolerance must be >= 0.");
            if (!HasPath) return false;

            bool advanced = false;
            float limit = tolerance * tolerance;
            while (index < waypoints.Count && (waypoints[index] - position).sqrMagnitude <= limit) {
                index++;
                advanced = true;
            }

            return advanced;
        }

        /// <summary>Unit vector from the position towards the current waypoint; zero when there is none.</summary>
        public Vector3 DesiredDirection(Vector3 position) {
            if (!TryGetTarget(out Vector3 target)) return Vector3.zero;

            Vector3 delta = target - position;
            float length = delta.magnitude;
            return length < 1e-6f ? Vector3.zero : delta * (1f / length);
        }

        /// <summary>Distance left to travel: to the current waypoint, then along the rest of the path. 0 when finished.</summary>
        public float RemainingDistance(Vector3 position) {
            if (!HasPath || index >= waypoints.Count) return 0f;

            float total = (waypoints[index] - position).magnitude;
            for (int i = index; i < waypoints.Count - 1; i++) total += (waypoints[i + 1] - waypoints[i]).magnitude;
            return total;
        }
    }
}