using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools.Brush {
    /// <summary>Mouse-to-world helpers for the Scene view. No state.</summary>
    internal static class ScenePointer {
        /// <summary>Intersects the mouse ray with the horizontal grid plane at planeY.</summary>
        public static bool TryGroundPoint(Vector2 mousePosition, float planeY, out Vector3 point) {
            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            var plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));

            if (plane.Raycast(ray, out float distance)) {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }

        /// <summary>
        /// Reads how far the mouse is from anchor along an arbitrary axis, using a camera-facing plane that contains the axis.
        /// Used to pull a carve in or out of a face.
        /// </summary>
        public static bool TryAxisOffset(Vector2 mousePosition, SceneView sceneView, Vector3 anchor, Vector3 axis, out float offset) {
            Vector3 viewDirection = sceneView.camera.transform.forward;
            Vector3 planeNormal = viewDirection - axis * Vector3.Dot(viewDirection, axis);

            if (planeNormal.sqrMagnitude < 0.0001f) {
                planeNormal = Vector3.Cross(axis, Vector3.up);
                if (planeNormal.sqrMagnitude < 0.0001f) planeNormal = Vector3.Cross(axis, Vector3.right);
            }

            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            var plane = new Plane(planeNormal.normalized, anchor);

            if (plane.Raycast(ray, out float distance)) {
                offset = Vector3.Dot(ray.GetPoint(distance) - anchor, axis);
                return true;
            }

            offset = 0f;
            return false;
        }

        /// <summary>
        /// Reads a world-space height from the mouse by intersecting a vertical plane that passes through
        /// anchor and faces the camera, so moving the mouse up/down moves the height up/down.
        /// </summary>
        public static bool TryHeight(Vector2 mousePosition, SceneView sceneView, Vector3 anchor, out float worldY) {
            Vector3 normal = sceneView.camera.transform.forward;
            normal.y = 0f;
            normal = normal.sqrMagnitude < 0.0001f ? Vector3.forward : normal.normalized;

            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            var plane = new Plane(normal, anchor);

            if (plane.Raycast(ray, out float distance)) {
                worldY = ray.GetPoint(distance).y;
                return true;
            }

            worldY = 0f;
            return false;
        }
    }
}
