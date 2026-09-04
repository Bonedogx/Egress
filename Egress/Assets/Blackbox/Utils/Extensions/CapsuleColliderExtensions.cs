using UnityEngine;

namespace Blackbox.Utils.Extensions {
    public static class CapsuleColliderExtensions {
        /// <summary>
        /// Sets a Capsule Collider's Height
        /// </summary>
        /// <param name="collider">Capsule Collider Instance</param>
        /// <param name="height">New Height to set Capsule Collider</param>
        public static void SetColliderHeight(this CapsuleCollider collider, float height) {
            collider.height = height;
        }
        
        /// <summary>
        /// Sets the Dimensions of a Capsule Collider
        /// </summary>
        /// <param name="collider">Capsule Collider Instance</param>
        /// <param name="radius">Radius of the Capsule Collider</param>
        /// <param name="height">Height Capsule Collider</param>
        public static void SetDimensions(this CapsuleCollider collider, float radius, float height) {
            collider.radius = radius;
            collider.height = height;
        }
    }
}