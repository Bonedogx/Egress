using UnityEngine;

namespace Blackbox.Runtime.Movement.CapsuleUtils {
    public static class CapsuleUtility {
        /// <summary>
        /// Calculates a new capsule center while keeping its bottom
        /// at the same world-space position.
        /// </summary>
        public static Vector3 GetCenterKeepingBottom(Vector3 currentCenter, Vector3 up,
            float currentHeight, float targetHeight) {
            
            up = up.normalized;
            float heightDifference = targetHeight - currentHeight;

            return currentCenter + up * (heightDifference * 0.5f);
        }

        /// <summary>
        /// Calculates the two sphere centers that define an upright capsule.
        /// </summary>
        public static void GetCapsulePoints(Vector3 center, Vector3 up, 
            float height, float radius, out Vector3 bottom, out Vector3 top) {
            
            up = up.normalized;

            radius = Mathf.Max(0.001f, radius);
            height = Mathf.Max(height, radius * 2f);

            float halfSegment = (height * 0.5f) - radius;

            bottom = center - up * halfSegment;
            top = center + up * halfSegment;
        }

        /// <summary>
        /// Checks whether an upright capsule can occupy a position
        /// without overlapping geometry.
        /// </summary>
        public static bool HasClearance(Vector3 center, Vector3 up, float height, float radius,
            LayerMask collisionMask, float padding = 0f,
            QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore) {
            
            radius = Mathf.Max(0.001f, radius - padding);
            height = Mathf.Max(height, radius * 2f);

            GetCapsulePoints(center, up, height, radius, out Vector3 bottom, out Vector3 top);

            return !Physics.CheckCapsule(bottom, top, radius, collisionMask, triggerInteraction);
        }

        /// <summary>
        /// Checks whether a capsule can expand while keeping
        /// its bottom in the same position.
        /// </summary>
        public static bool CanExpand(Vector3 currentCenter, Vector3 up, 
            float currentHeight, float targetHeight, float radius, LayerMask collisionMask, float padding = 0.02f) {
            
            Vector3 targetCenter = GetCenterKeepingBottom(currentCenter, up, currentHeight, targetHeight);

            return HasClearance(targetCenter, up, targetHeight, radius, collisionMask, padding);
        }
    }
}