using System;
using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>
    /// Moves a velocity towards a desired velocity without exceeding acceleration or deceleration limits.
    /// Used by movement controllers; pure maths.
    /// </summary>
    public static class VelocityLimiter {
        /// <summary>
        /// Returns the new velocity after <paramref name="deltaTime"/>. The change in velocity is capped at
        /// <c>Acceleration * dt</c> when the desired speed is at least the current speed (speeding up or
        /// turning at constant speed) and at <c>Deceleration * dt</c> when the desired speed is lower
        /// (braking). If the desired velocity is reachable within the cap it is returned exactly.
        /// </summary>
        /// <param name="current">Current velocity.</param>
        /// <param name="desired">Velocity to move towards.</param>
        /// <param name="deltaTime">Frame time in seconds.</param>
        /// <param name="acceleration">Speed-up limit in m/s².</param>
        /// <param name="deceleration">Braking limit in m/s².</param>
        /// <exception cref="ArgumentOutOfRangeException">Delta time is negative/not finite, or a limit is not positive.</exception>
        public static Vector3 Step(Vector3 current, Vector3 desired, float deltaTime, float acceleration, float deceleration) {
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "Delta time must be a finite number >= 0.");
            if (!(acceleration > 0f) || float.IsInfinity(acceleration))
                throw new ArgumentOutOfRangeException(nameof(acceleration), acceleration, "Acceleration must be a finite number > 0.");
            if (!(deceleration > 0f) || float.IsInfinity(deceleration))
                throw new ArgumentOutOfRangeException(nameof(deceleration), deceleration, "Deceleration must be a finite number > 0.");

            Vector3 delta = desired - current;
            float distance = delta.magnitude;
            if (distance <= 0f) return desired;

            bool braking = desired.sqrMagnitude < current.sqrMagnitude;
            float maxChange = (braking ? deceleration : acceleration) * deltaTime;
            if (distance <= maxChange) return desired;

            return current + delta * (maxChange / distance);
        }
    }
}