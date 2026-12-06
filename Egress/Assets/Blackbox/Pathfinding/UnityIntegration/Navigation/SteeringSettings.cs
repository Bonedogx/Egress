using System;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>
    /// Motion limits used by <see cref="PathSteering"/> and <see cref="VelocityLimiter"/>. Immutable and
    /// validated. Use <see cref="Default"/> or the explicit constructor: <c>default(SteeringSettings)</c> and
    /// <c>new SteeringSettings()</c> are all zeros, which is invalid and rejected where used.
    /// </summary>
    public readonly struct SteeringSettings {
        /// <summary>4 m/s top speed, 8 m/s² acceleration and deceleration, 0.2 m stopping distance and waypoint tolerance.</summary>
        public static SteeringSettings Default => new SteeringSettings(4f, 8f, 8f, 0.2f, 0.2f);

        /// <summary>Top speed in metres per second.</summary>
        public float MaxSpeed { get; }

        /// <summary>Maximum rate of speed increase, in m/s².</summary>
        public float Acceleration { get; }

        /// <summary>Maximum rate of speed decrease, in m/s². Also sets how early the agent starts slowing for the destination.</summary>
        public float Deceleration { get; }

        /// <summary>The agent has arrived once the remaining path length is at most this many metres.</summary>
        public float StoppingDistance { get; }

        /// <summary>A waypoint counts as reached within this distance (grown automatically for fast agents).</summary>
        public float WaypointTolerance { get; }

        public bool IsValid => MaxSpeed > 0f;

        /// <exception cref="ArgumentOutOfRangeException">A value is not a finite number in its valid range.</exception>
        public SteeringSettings(float maxSpeed = 4f, float acceleration = 8f, float deceleration = 8f,
            float stoppingDistance = 0.2f, float waypointTolerance = 0.2f) {
            Check(maxSpeed, nameof(maxSpeed), 0.0001f);
            Check(acceleration, nameof(acceleration), 0.0001f);
            Check(deceleration, nameof(deceleration), 0.0001f);
            Check(stoppingDistance, nameof(stoppingDistance), 0.01f);
            Check(waypointTolerance, nameof(waypointTolerance), 0.01f);

            MaxSpeed = maxSpeed;
            Acceleration = acceleration;
            Deceleration = deceleration;
            StoppingDistance = stoppingDistance;
            WaypointTolerance = waypointTolerance;
        }

        private static void Check(float value, string name, float minimum) {
            if (!(value >= minimum) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, $"Must be a finite number >= {minimum}.");
        }
    }
}