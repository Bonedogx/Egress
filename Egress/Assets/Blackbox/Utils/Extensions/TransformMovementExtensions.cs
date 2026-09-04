using UnityEngine;

namespace Blackbox.Utils.Extensions {
    public static class TransformMovementExtensions {
        /// <summary>
        /// Flattens a direction onto the XZ plane and re-normalizes it. 
        /// </summary>
        /// <param name="direction">Vector3 Direction to Flatten</param>
        /// <returns>Returns a new Vector3 Flatten direction.</returns>
        public static Vector3 Flatten(this Vector3 direction) {
            direction.y = 0;
            return direction.normalized;
        }
        
        /// <summary>
        /// Returns true if the transform's forward is within angleThreshold of a target direction.
        /// </summary>
        /// <param name="t">Transform Instance</param>
        /// <param name="targetDirection">Vector3 target direction that Transform is checking is facing</param>
        /// <param name="angleThreshold">Angle Threshold, Default: 15 degrees</param>
        /// <returns></returns>
        public static bool IsFacing(this Transform t, Vector3 targetDirection, float angleThreshold = 15f) {
            return Vector3.Angle(t.forward, targetDirection) <= angleThreshold;
        }

        /// <summary>
        /// Smoothly rotates a transform to face a movement direction, ignoring vertical component.
        /// Using Quaternion.Slerp. 
        /// </summary>
        /// <param name="t">Transform Instance</param>
        /// <param name="direction">Direction to face</param>
        /// <param name="rotationSpeed">Speed in which transform instance will rotate</param>
        /// <param name="deltaTime">Time that the Transform instance will rotate.</param>
        public static void FaceDirection(this Transform t, Vector3 direction, float rotationSpeed, float deltaTime) {
            if (direction.sqrMagnitude < 0.0001f) return;
            var target = Quaternion.LookRotation(direction.Flatten());
            t.rotation = Quaternion.Slerp(t.rotation, target, rotationSpeed * deltaTime);
        }
    }
}