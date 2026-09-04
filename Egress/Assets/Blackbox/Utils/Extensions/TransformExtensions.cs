using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Utils.Extensions {
    public static class TransformExtensions {
        /// <summary>
        /// Check if the transform is within a certain distance and optionally within a certain angle (FOV) from the target transform.
        /// </summary>
        /// <param name="source">The transform to check.</param>
        /// <param name="target">The target transform to compare the distance and optional angle with.</param>
        /// <param name="maxDistance">The maximum distance allowed between the two transforms.</param>
        /// <param name="maxAngle">The maximum allowed angle between the transform's forward vector and the direction to the target (default is 360).</param>
        /// <returns>True if the transform is within range and angle (if provided) of the target, false otherwise.</returns>
        public static bool InRangeOf(this Transform source, Transform target, float maxDistance, float maxAngle = 360f) {
            Vector3 directionToTarget = (target.position - source.position).With(y: 0);
            return directionToTarget.magnitude <= maxDistance && Vector3.Angle(source.forward, directionToTarget) <= maxAngle / 2;
        }
        
        /// <summary>
        /// Retrieves all the children of a given Transform.
        /// </summary>
        /// <remarks>
        /// This method can be used with LINQ to perform operations on all child Transforms. For example,
        /// you could use it to find all children with a specific tag, to disable all children, etc.
        /// Transform implements IEnumerable and the GetEnumerator method which returns an IEnumerator of all its children.
        /// </remarks>
        /// <param name="parent">The Transform to retrieve children from.</param>
        /// <returns>An IEnumerable&lt;Transform&gt; containing all the child Transforms of the parent.</returns>    
        public static IEnumerable<Transform> Children(this Transform parent) {
            foreach (Transform child in parent) {
                yield return child;
            }
        }

        /// <summary>
        /// Resets transform's position, scale and rotation
        /// </summary>
        /// <param name="transform">Transform to use</param>
        public static void Reset(this Transform transform) {
            transform.position = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }
        
        /// <summary>
        /// Destroys all child game objects of the given transform.
        /// </summary>
        /// <param name="parent">The Transform whose child game objects are to be destroyed.</param>
        public static void DestroyChildren(this Transform parent) {
            parent.ForEveryChild(child => Object.Destroy(child.gameObject));
        }

        /// <summary>
        /// Immediately destroys all child game objects of the given transform.
        /// </summary>
        /// <param name="parent">The Transform whose child game objects are to be immediately destroyed.</param>
        public static void DestroyChildrenImmediate(this Transform parent) {
            parent.ForEveryChild(child => Object.DestroyImmediate(child.gameObject));
        }

        /// <summary>
        /// Enables all child game objects of the given transform.
        /// </summary>
        /// <param name="parent">The Transform whose child game objects are to be enabled.</param>
        public static void EnableChildren(this Transform parent) {
            parent.ForEveryChild(child => child.gameObject.SetActive(true));
        }

        /// <summary>
        /// Disables all child game objects of the given transform.
        /// </summary>
        /// <param name="parent">The Transform whose child game objects are to be disabled.</param>
        public static void DisableChildren(this Transform parent) {
            parent.ForEveryChild(child => child.gameObject.SetActive(false));
        }

        /// <summary>
        /// Executes a specified action for each child of a given transform.
        /// </summary>
        /// <param name="parent">The parent transform.</param>
        /// <param name="action">The action to be performed on each child.</param>
        /// <remarks>
        /// This method iterates over all child transforms in reverse order and executes a given action on them.
        /// The action is a delegate that takes a Transform as parameter.
        /// </remarks>
        public static void ForEveryChild(this Transform parent, System.Action<Transform> action) {
            for (var i = parent.childCount - 1; i >= 0; i--) {
                action(parent.GetChild(i));
            }
        }
        
        /// <summary>
        /// Returns the player's desired movement direction in world space, projected
        /// flat onto the XZ plane from camera orientation and raw input axes.
        /// Works with any camera transform — no PlayerController dependency.
        /// <param name="cameraOrientation">The camera or orientation transform to move relative to.</param>
        /// <param name="horizontal">Raw horizontal input (-1 to 1).</param>
        /// <param name="vertical">Raw vertical input (-1 to 1).</param>
        /// </summary>
        public static Vector3 GetWishDirection(this Transform _, Transform cameraOrientation,
            float horizontal, float vertical) {
            Vector3 cameraForward = Vector3.ProjectOnPlane(cameraOrientation.forward, Vector3.up).normalized;
            return (cameraForward * vertical + cameraOrientation.right * horizontal).normalized;
        }
 
        /// <summary>
        /// Overload that accepts a Vector2 input directly (x = horizontal, y = vertical).
        /// Useful when reading from InputSystem's Move action.
        /// </summary>
        public static Vector3 GetWishDirection(this Transform transform, Transform cameraOrientation, Vector2 input) {
            return transform.GetWishDirection(cameraOrientation, input.x, input.y);
        }
 
        /// <summary>
        /// Returns true if this transform is standing on a slope within maxSlopeAngle degrees.
        /// Writes the hit data into slopeHit so callers can reuse it for GetSlopeMoveDirection.
        /// <param name="height">Collider height (used to determine raycast origin offset).</param>
        /// <param name="maxSlopeAngle">Slopes steeper than this are not considered walkable.</param>
        /// <param name="slopeHit">The RaycastHit populated if a slope is detected.</param>
        /// </summary>
        public static bool IsOnSlope(this Transform transform, float height, float maxSlopeAngle,
            out RaycastHit slopeHit) {
            if (!Physics.Raycast(transform.position, Vector3.down,
                    out slopeHit, height * 0.5f + 0.3f)) {
                return false;
            }
 
            float angle = Vector3.Angle(Vector3.up, slopeHit.normal);
            return angle < maxSlopeAngle && angle != 0;
        }
 
        /// <summary>
        /// Overload with a layer mask — restricts the slope raycast to specific layers,
        /// preventing false positives from thin colliders like enemy hitboxes.
        /// </summary>
        public static bool IsOnSlope(this Transform transform, float height, float maxSlopeAngle,
            LayerMask groundMask, out RaycastHit slopeHit) {
            if (!Physics.Raycast(transform.position, Vector3.down,
                    out slopeHit, height * 0.5f + 0.3f, groundMask)) {
                return false;
            }
 
            float angle = Vector3.Angle(Vector3.up, slopeHit.normal);
            return angle < maxSlopeAngle && angle != 0;
        }
 
        /// <summary>
        /// Projects a world-space direction onto the slope surface from a RaycastHit.
        /// Call after confirming IsOnSlope to get a direction that follows the slope geometry.
        /// </summary>
        public static Vector3 GetSlopeMoveDirection(this Transform _, Vector3 direction, RaycastHit slopeHit) {
            return Vector3.ProjectOnPlane(direction, slopeHit.normal).normalized;
        }
 
        /// <summary>
        /// Returns true if a wall exists to the right of this transform within checkDistance.
        /// Uses a SphereCast for more forgiving detection than a simple raycast.
        /// <param name="height">Used to offset the cast origin to mid-body height.</param>
        /// <param name="checkDistance">How far to check for a wall.</param>
        /// <param name="wallMask">Layers considered as walls.</param>
        /// <param name="hit">The wall hit, if any.</param>
        /// </summary>
        public static bool IsWallRight(this Transform transform, float height, float checkDistance,
            LayerMask wallMask, out RaycastHit hit) {
            Vector3 origin = transform.position + Vector3.up * (height * 0.5f);
            return Physics.SphereCast(origin, 0.3f, transform.right, out hit, checkDistance, wallMask);
        }
 
        /// <summary>
        /// Returns true if a wall exists to the left of this transform within checkDistance.
        /// </summary>
        public static bool IsWallLeft(this Transform transform, float height, float checkDistance,
            LayerMask wallMask, out RaycastHit hit) {
            Vector3 origin = transform.position + Vector3.up * (height * 0.5f);
            return Physics.SphereCast(origin, 0.3f, -transform.right, out hit, checkDistance, wallMask);
        }
 
        /// <summary>
        /// Checks both sides for walls in one call. Returns true if either side has a wall.
        /// <param name="wallRight">True if a wall is detected to the right.</param>
        /// <param name="wallLeft">True if a wall is detected to the left.</param>
        /// <param name="rightHit">Hit data for the right wall, if any.</param>
        /// <param name="leftHit">Hit data for the left wall, if any.</param>
        /// </summary>
        public static bool CheckSideWalls(this Transform transform, float height, float checkDistance,
            LayerMask wallMask, out bool wallRight, out bool wallLeft,
            out RaycastHit rightHit, out RaycastHit leftHit) {
            wallRight = transform.IsWallRight(height, checkDistance, wallMask, out rightHit);
            wallLeft  = transform.IsWallLeft(height, checkDistance, wallMask, out leftHit);
            return wallRight || wallLeft;
        }
 
        /// <summary>
        /// Returns true if the body can stand up — no geometry directly above within height.
        /// Use before exiting crouch or slide to avoid clipping into a ceiling.
        /// </summary>
        public static bool CanStandUp(this Transform transform, float height) {
            return !Physics.Raycast(transform.position, Vector3.up, height);
        }
 
        /// <summary>
        /// Performs a SphereCast downward to check if the character is grounded.
        /// More forgiving than a raycast for uneven terrain and ledge edges.
        /// <param name="height">Used to offset the cast origin.</param>
        /// <param name="groundMask">Layers considered ground.</param>
        /// <param name="hit">The ground hit, if grounded.</param>
        /// </summary>
        public static bool IsGrounded(this Transform transform, float height, LayerMask groundMask,
            out RaycastHit hit) {
            return Physics.SphereCast(transform.position, 0.2f, Vector3.down,
                out hit, height * 0.5f + 0.05f, groundMask);
        }
    }
}