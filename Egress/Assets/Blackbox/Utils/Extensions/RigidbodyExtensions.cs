using UnityEngine;

namespace Blackbox.Utils.Extensions {
    public static class RigidbodyExtensions {
        /// <summary>
        /// Sets a Rigidbody's horizontal velocity to zero while maintaining it Y linear velocity
        /// </summary>
        /// <param name="rb">Rigidbody component to set horizontal velocity to zero</param>
        public static void ZeroHorizontalVelocity(this Rigidbody rb) {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
        
        /// <summary>
        /// Sets a Rigidbody's Vertical velocity to zero while maintaining it X, and Z linear velocity
        /// </summary>
        /// <param name="rb">Rigidbody component to set horizontal velocity to zero</param>
        public static void ZeroVerticalVelocity(this Rigidbody rb) {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        }
        
        /// <summary>
        /// Change the direction of the Rigidbody's velocity while maintaining speed. 
        /// </summary>
        /// <param name="rb">Rigidbody component to change direction</param>
        /// <param name="direction">The new direction to change in the Rigidbody component. </param>
        /// <returns></returns>
        public static Rigidbody ChangeDirection(this Rigidbody rb, Vector3 direction) {
            if(direction.sqrMagnitude == 0f) return rb;
            direction.Normalize();
            #if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = direction * rb.linearVelocity.magnitude;
            #else
            rb.velocity = direction * rb.velocity.magnitude;
            #endif
            return rb;
        }
        
        /// <summary>
        /// Stops a Rigidbody velocity by setting the velocity to zero. 
        /// </summary>
        /// <param name="rb">Rigidbody component to stop</param>
        /// <returns>Modified Rigidbody for chaining in a method.</returns>
        public static Rigidbody Stop(this Rigidbody rb) {
            #if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
            #else
            rb.velocity = Vector3.zero;
            #endif
            
            return rb;
        }
        
        /// <summary>
        /// Returns the velocity magnitude on the XZ plane only, ignoring vertical movement.
        /// Useful for animation thresholds, speed checks, and drag calculations.
        /// </summary>
        public static float GetHorizontalSpeed(this Rigidbody rb) {
            return new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
        }
 
        /// <summary>
        /// Returns the current velocity projected flat onto the XZ plane.
        /// Useful when you need both direction and magnitude without the vertical component.
        /// </summary>
        public static Vector3 GetHorizontalVelocity(this Rigidbody rb) {
            return new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        }
 
        /// <summary>
        /// Replaces only the horizontal (XZ) components of velocity, preserving the current Y.
        /// Useful for clamping ground movement without fighting gravity.
        /// </summary>
        public static void SetHorizontalVelocity(this Rigidbody rb, Vector3 horizontalVelocity) {
            rb.linearVelocity = new Vector3(horizontalVelocity.x, rb.linearVelocity.y, horizontalVelocity.z);
        }
 
        /// <summary>
        /// Clamps horizontal (XZ) speed to maxSpeed without touching vertical velocity.
        /// Drop this into FixedUpdate as a speed cap after applying forces.
        /// </summary>
        public static void ClampHorizontalSpeed(this Rigidbody rb, float maxSpeed) {
            Vector3 flat = rb.GetHorizontalVelocity();
            if (flat.magnitude > maxSpeed)
                rb.SetHorizontalVelocity(flat.normalized * maxSpeed);
        }
 
        /// <summary>
        /// Quake-style air strafing. Adds velocity toward wishDir without exceeding
        /// maxSpeed in that direction, giving responsive air control without full momentum loss.
        /// <param name="wishDir">Desired movement direction (should be normalized).</param>
        /// <param name="maxSpeed">Max speed to allow in the wish direction.</param>
        /// <param name="accelGain">Units of speed added per second (strafeGain in your data).</param>
        /// </summary>
        public static void AirAccelerate(this Rigidbody rb, Vector3 wishDir, float maxSpeed, float accelGain) {
            float currentSpeed = Vector3.Dot(rb.linearVelocity, wishDir);
            float addSpeed = maxSpeed - currentSpeed;
            if (addSpeed <= 0f) return;
 
            float accelSpeed = Mathf.Min(accelGain * Time.deltaTime, addSpeed);
            rb.linearVelocity += wishDir * accelSpeed;
        }
 
        /// <summary>
        /// Zeroes out only the vertical (Y) component of velocity.
        /// Useful before applying a jump force so gravity-accrued downward velocity
        /// does not reduce jump height.
        /// </summary>
        public static void ResetVerticalVelocity(this Rigidbody rb) {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        }
 
        /// <summary>
        /// Returns true if the body is moving faster than threshold on the XZ plane.
        /// Handy for triggering sprint FX, camera FOV changes, or animation blending.
        /// </summary>
        public static bool IsMovingFasterThan(this Rigidbody rb, float threshold) {
            return rb.GetHorizontalSpeed() > threshold;
        }

    }
}
