using UnityEngine;

namespace Blackbox.Runtime.Movement.ControllerUtils {
    public static class PlayerControllerUtils {
        /// <summary>
        /// Returns the player's desired movement direction in world space, projected
        /// flat onto the XZ plane from camera orientation and raw input axes.
        /// Works with any camera transform — no PlayerController dependency.
        /// <param name="cameraOrientation">The camera or orientation transform to move relative to.</param>
        /// <param name="horizontal">Raw horizontal input (-1 to 1).</param>
        /// <param name="vertical">Raw vertical input (-1 to 1).</param>
        /// </summary>
        private static Vector3 GetWishDirection(this Transform _, Transform cameraOrientation,
            float horizontal, float vertical) {
            Vector3 cameraForward = Vector3.ProjectOnPlane(cameraOrientation.forward, Vector3.up).normalized;
            return (cameraForward * vertical + cameraOrientation.right * horizontal).normalized;
        }

        /// <summary>
        /// Overload that accepts a Vector2 input directly (x = horizontal, y = vertical).
        /// Useful when reading from InputSystem's Move action.
        /// </summary>
        /// <param name="transform">Transform Component on controller</param>
        /// <param name="cameraOrientation">Camera's transform</param>
        /// <param name="input">Input direction</param>
        /// <returns>Returns the direction in which the controller wants to move. </returns>
        public static Vector3 GetWishDirection(this Transform transform, Transform cameraOrientation, Vector2 input) {
            return transform.GetWishDirection(cameraOrientation, input.x, input.y);
        }

        /// <summary>
        /// Returns true if this transform is standing on a slope within maxSlopeAngle degrees.
        /// Writes the hit data into slopeHit so callers can reuse it for GetSlopeMoveDirection.
        /// </summary>
        /// <param name="transform">Transform Component on controller.</param>
        /// <param name="height">height collider on controller.</param>
        /// <param name="maxSlopeAngle">Slope angle in which controller is able to still move. </param>
        /// <param name="slopeHit">RaycastHit (Ground Sensor)</param>
        /// <returns></returns>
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
        /// Bool check to see if a controller is on a slope.
        /// </summary>
        /// <param name="transform">Transform Component on controller</param>
        /// <param name="height">height of collider on controller.</param>
        /// <param name="maxSlopeAngle">Slope angle in which controller is considered to no longer to be able to move on.</param>
        /// <param name="groundMask">Layer Masker in which ground is on.</param>
        /// <param name="slopeHit">Raycast Hit (Ground Sensor)</param>
        /// <returns>Returns true if the controller is on a slope. Return false if the ground is flat. </returns>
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
        /// <param name="_">Transform Component on controller.</param>
        /// <param name="direction">Input direction controller wants to go</param>
        /// <param name="slopeHit">RaycastHit (Ground sensor)</param>
        /// <returns>Returns a project on plane vector3 of the slope that the controller is on. </returns>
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
        /// <param name="transform">Transform Component of player controller</param>
        /// <param name="height">Height of Collider on controller. </param>
        /// <param name="checkDistance"></param>
        /// <param name="wallMask"></param>
        /// <param name="hit"></param>
        /// <returns></returns>
        public static bool IsWallLeft(this Transform transform, float height, float checkDistance,
            LayerMask wallMask, out RaycastHit hit) {
            Vector3 origin = transform.position + Vector3.up * (height * 0.5f);
            return Physics.SphereCast(origin, 0.3f, -transform.right, out hit, checkDistance, wallMask);
        }

        /// <summary>
        /// Checks both sides for walls in one call. Returns true if either side has a wall.
        /// </summary>
        /// <param name="transform">Transform Component of controller</param>
        /// <param name="height">height of collider</param>
        /// <param name="checkDistance">How far the distance is to check for walls</param>
        /// <param name="wallMask">Layer mask if any (Can be used on Everything option.)</param>
        /// <param name="wallRight">Can use the IsWallRight static method</param>
        /// <param name="wallLeft">Can use IsWallLeft static method</param>
        /// <param name="rightHit">out bool for right hit</param>
        /// <param name="leftHit">out bool for left hit</param>
        /// <returns>Return true if both walls are next to the player. Returns false if not. </returns>
        public static bool CheckSideWalls(this Transform transform, float height, float checkDistance,
            LayerMask wallMask, out bool wallRight, out bool wallLeft,
            out RaycastHit rightHit, out RaycastHit leftHit) {
            wallRight = transform.IsWallRight(height, checkDistance, wallMask, out rightHit);
            wallLeft = transform.IsWallLeft(height, checkDistance, wallMask, out leftHit);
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

        /// <summary>
        /// Applies Gravity while clamping downward velocity
        /// </summary>
        /// <param name="velocity">Current Velocity</param>
        /// <param name="gravity">Gravity applied to velocity</param>
        /// <param name="terminalVelocity">Speed limit applied when falling</param>
        /// <param name="deltaTime">Running time delta</param>
        /// <returns></returns>
        public static Vector3 ApplyGravity(this Vector3 velocity, float gravity, float terminalVelocity,
            float deltaTime) {
            velocity.y += gravity * deltaTime;
            velocity.y = Mathf.Max(velocity.y, -terminalVelocity);
            return velocity;
        }

        public static bool TryFindMantle(Transform origin, float forwardDistance, float sphereRadius, float maxHeight,
            float minWallAngle, LayerMask layerMask, out Vector3 mantlePosition, out RaycastHit wallHit,
            out RaycastHit topHit     ) {
            mantlePosition = Vector3.zero;
            wallHit = default;
            topHit = default;

            //Finds a wall
            if (!Physics.SphereCast(origin.position, sphereRadius, origin.forward, out wallHit,
                    forwardDistance, layerMask, QueryTriggerInteraction.Ignore)) {
                return false;
            }

            // Facing wall check
            float wallAlignment = Vector3.Dot(-wallHit.normal, origin.forward);
            if (wallAlignment < minWallAngle) {
                return false;
            }

            // Finds the top of the obstacle
            Vector3 topCheckOrigin = wallHit.point - wallHit.normal * 0.5f + Vector3.up * 0.5f;
            if (!Physics.Raycast(topCheckOrigin, Vector3.down, out topHit, maxHeight, layerMask,
                    QueryTriggerInteraction.Ignore)) {
                return false;
            }

            // Makes sure the player can reach the top
            Vector3 target = topHit.point + Vector3.up * 0.05f;
            if (Physics.Linecast(origin.position + Vector3.up * 0.5f, target + Vector3.up * 0.5f, layerMask,
                    QueryTriggerInteraction.Ignore)) {
                return false;
            }

            // Makes sure that there is room above the mantle
            if (Physics.Linecast(
                    target + Vector3.up * 0.2f,
                    target + Vector3.up * 1.8f,
                    layerMask,
                    QueryTriggerInteraction.Ignore)) {
                return false;
            }

            mantlePosition = target;

            return true;
            
        }
    }
}