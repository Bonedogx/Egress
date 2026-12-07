using UnityEngine;

namespace Blackbox.Runtime.Movement.GrappleSystem {
    public static class GrapplePhysics {
        /// <summary>
        /// Calculates gravity acceleration along the tangent
        /// of the rope, producing pendulum-like swing movement.
        /// </summary>
        public static Vector3 CalculateSwingAcceleration(Vector3 position, Vector3 anchor, Vector3 gravity) {
            Vector3 ropeDirection = position - anchor;

            if (ropeDirection.sqrMagnitude < 0.001f) return Vector3.zero;

            ropeDirection.Normalize();

            // Remove the component of gravity acting along the rope.
            return Vector3.ProjectOnPlane(gravity, ropeDirection);
        }

        /// <summary>
        /// Calculates the velocity after applying swing gravity,
        /// optional player input acceleration, and air drag.
        /// </summary>
        public static Vector3 CalculateSwingVelocity(Vector3 velocity, Vector3 position, 
            Vector3 anchor, Vector3 gravity,
            Vector3 inputAcceleration, float gravityMultiplier, float airDrag, float deltaTime) {
            if (deltaTime <= 0f) return velocity;

            Vector3 acceleration = CalculateSwingAcceleration(position, anchor, gravity)
                                   * gravityMultiplier;

            // Player-controlled acceleration is also kept
            // tangent to the rope.
            Vector3 ropeDirection = (position - anchor).normalized;

            inputAcceleration = Vector3.ProjectOnPlane(inputAcceleration, ropeDirection);

            acceleration += inputAcceleration;

            velocity += acceleration * deltaTime;

            // Apply simple linear air resistance.
            velocity *= Mathf.Clamp01(1f - airDrag * deltaTime);

            return velocity;
        }

        /// <summary>
        /// Keeps the character within the rope's maximum length.
        /// Also removes velocity directed outward from the anchor.
        /// </summary>
        public static void ConstrainRope(ref Vector3 position, ref Vector3 velocity, Vector3 anchor,
            float ropeLength, float ropeSlack = 0f) { 
            
            float maximumDistance = Mathf.Max(0.01f, ropeLength + ropeSlack);

            Vector3 offset = position - anchor;
            float distance = offset.magnitude;

            if (distance <= maximumDistance || distance <= Mathf.Epsilon) return;

            Vector3 ropeDirection = offset / distance;

            // Move the character back onto the rope boundary.
            position = anchor + ropeDirection * maximumDistance;

            // Remove outward radial velocity.
            float outwardVelocity = Vector3.Dot(velocity, ropeDirection);

            if (outwardVelocity > 0f) { 
                velocity -= ropeDirection * outwardVelocity;
            }
        }

        /// <summary>
        /// Returns the direction from the anchor to the character.
        /// </summary>
        public static Vector3 GetRopeDirection(Vector3 position, Vector3 anchor) {
            return (position - anchor).normalized;
        }

        /// <summary>
        /// Returns the current distance between the character and anchor.
        /// </summary>
        public static float GetRopeDistance(Vector3 position, Vector3 anchor) {
            return Vector3.Distance(position, anchor);
        }

        /// <summary>
        /// Returns the amount of rope currently available.
        /// </summary>
        public static float GetRemainingRopeLength(Vector3 position, Vector3 anchor, float ropeLength) {
            return Mathf.Max(0f, ropeLength - GetRopeDistance(position, anchor));
        }
    }
}