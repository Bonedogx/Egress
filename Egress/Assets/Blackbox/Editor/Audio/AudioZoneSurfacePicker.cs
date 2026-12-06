using Blackbox.Editor.SmartMouse;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Audio.Zones {
    /// <summary>
    /// Turns a Scene view mouse position into a world point for Drawing Mode: colliders first, then mesh
    /// triangles (via Smart Mouse's collider-free raycast), then a horizontal plane so you can still draw
    /// in an empty scene.
    /// </summary>
    internal static class AudioZoneSurfacePicker {
        private const float MaxColliderDistance = 5000f;

        /// <param name="mouse">Scene view GUI mouse position.</param>
        /// <param name="excludeRoot">Hierarchy that can never be drawn on (the emitter object). May be null.</param>
        /// <param name="fallbackHeight">World Y of the plane used when no surface is hit.</param>
        public static bool TryPick(Vector2 mouse, Transform excludeRoot, float fallbackHeight, out Vector3 point) {
            Ray ray = HandleUtility.GUIPointToWorldRay(mouse);
            Vector3 lift = Vector3.up * AudioZoneDrawSettings.HeightOffset;

            if (AudioZoneDrawSettings.DrawOnCollider && TryPickCollider(ray, excludeRoot, out point)) {
                point += lift;
                return true;
            }

            if (AudioZoneDrawSettings.DrawOnMesh &&
                SmartMouseRaycast.TryRaycastNearest(mouse, out MeshRaycastHit hit, t => IsUnder(t, excludeRoot))) {
                point = hit.Point + lift;
                return true;
            }

            var plane = new Plane(Vector3.up, new Vector3(0f, fallbackHeight, 0f));
            if (plane.Raycast(ray, out float enter)) {
                point = ray.GetPoint(enter);
                return true;
            }

            point = default;
            return false;
        }

        private static bool TryPickCollider(Ray ray, Transform excludeRoot, out Vector3 point) {
            point = default;
            Physics.SyncTransforms();

            RaycastHit[] hits = Physics.RaycastAll(ray, MaxColliderDistance, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;

            foreach (RaycastHit hit in hits) {
                if (IsUnder(hit.collider.transform, excludeRoot) || hit.distance >= best) continue;
                best = hit.distance;
                point = hit.point;
                found = true;
            }

            return found;
        }

        private static bool IsUnder(Transform t, Transform root) => root != null && (t == root || t.IsChildOf(root));
    }
}