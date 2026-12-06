using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>What a movement controller needs to know this frame. Produced by <see cref="PathSteering"/>.</summary>
    public readonly struct SteeringOutput {
        /// <summary>False when there is no path to follow.</summary>
        public readonly bool HasPath;

        /// <summary>True once the agent is within the stopping distance of the end of the path (or has passed every waypoint).</summary>
        public readonly bool ReachedDestination;

        /// <summary>Velocity the agent wants now: towards the next waypoint at the braking-limited speed. Zero when idle or arrived.</summary>
        public readonly Vector3 DesiredVelocity;

        /// <summary>The speed part of <see cref="DesiredVelocity"/>.</summary>
        public readonly float DesiredSpeed;

        /// <summary>Path length left to travel (0 without a path).</summary>
        public readonly float RemainingDistance;

        /// <summary>True when <see cref="SteeringTarget"/> holds the waypoint being approached.</summary>
        public readonly bool HasSteeringTarget;

        /// <summary>The waypoint being approached.</summary>
        public readonly Vector3 SteeringTarget;

        public SteeringOutput(bool hasPath, bool reachedDestination, Vector3 desiredVelocity, float desiredSpeed,
            float remainingDistance, bool hasSteeringTarget, Vector3 steeringTarget) {
            HasPath = hasPath;
            ReachedDestination = reachedDestination;
            DesiredVelocity = desiredVelocity;
            DesiredSpeed = desiredSpeed;
            RemainingDistance = remainingDistance;
            HasSteeringTarget = hasSteeringTarget;
            SteeringTarget = steeringTarget;
        }

        public static SteeringOutput None => default;
    }
}