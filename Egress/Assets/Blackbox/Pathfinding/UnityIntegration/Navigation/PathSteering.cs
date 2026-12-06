using System;
using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>
    /// Turns "where am I on the path" into "how fast and which way do I want to go". Pure maths with no
    /// engine objects and no movement: a controller feeds in the agent's position and velocity and
    /// applies the result however it likes (see <see cref="VelocityLimiter"/> for acceleration limits).
    /// </summary>
    /// <remarks>
    /// Speed profile: <c>min(MaxSpeed, sqrt(2 * Deceleration * remaining))</c>, the fastest speed from which
    /// the agent can still stop exactly at the end of the path using its deceleration limit. With the stopping
    /// distance d, the agent counts as arrived at <c>remaining &lt;= d</c> and then asks for zero velocity,
    /// so braking from the profile speed ends at about the path end. Waypoints are reached within
    /// <c>max(WaypointTolerance, speed * deltaTime)</c>, so a fast agent cannot step over a waypoint
    /// between frames. Sharp-corner slowing is not modelled.
    /// </remarks>
    public static class PathSteering {
        /// <summary>
        /// Advances <paramref name="cursor"/> past reached waypoints and computes this frame's steering.
        /// </summary>
        /// <param name="settings">Motion limits.</param>
        /// <param name="cursor">Path progress; modified (waypoints are consumed as they are reached).</param>
        /// <param name="position">The agent's current position, in the same space as the waypoints.</param>
        /// <param name="currentVelocity">The agent's current velocity (used to size the waypoint tolerance).</param>
        /// <param name="deltaTime">Frame time in seconds.</param>
        /// <exception cref="ArgumentException">Settings are default/invalid.</exception>
        /// <exception cref="ArgumentNullException">Cursor is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Delta time is negative or not finite.</exception>
        public static SteeringOutput Evaluate(SteeringSettings settings, PathCursor cursor, Vector3 position,
            Vector3 currentVelocity, float deltaTime) {
            if (!settings.IsValid) throw new ArgumentException("Steering settings are uninitialised.", nameof(settings));
            if (cursor == null) throw new ArgumentNullException(nameof(cursor));
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "Delta time must be a finite number >= 0.");

            if (!cursor.HasPath) return SteeringOutput.None;

            float tolerance = Mathf.Max(settings.WaypointTolerance, currentVelocity.magnitude * deltaTime);
            cursor.Advance(position, tolerance);

            float remaining = cursor.RemainingDistance(position);
            bool hasTarget = cursor.TryGetTarget(out Vector3 target);

            if (cursor.HasArrived || remaining <= settings.StoppingDistance) {
                return new SteeringOutput(true, true, Vector3.zero, 0f, remaining, hasTarget, target);
            }

            float speed = Mathf.Min(settings.MaxSpeed, Mathf.Sqrt(2f * settings.Deceleration * remaining));
            Vector3 velocity = cursor.DesiredDirection(position) * speed;
            return new SteeringOutput(true, false, velocity, speed, remaining, hasTarget, target);
        }
    }
}