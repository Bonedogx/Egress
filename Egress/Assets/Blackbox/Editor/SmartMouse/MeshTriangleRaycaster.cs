using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// Intersects a world-space ray directly against mesh triangles (Moller-Trumbore), rather than
    /// against a Collider. This is what lets hover selection work on meshes that have no collider at all.
    /// Vertex/triangle arrays are cached per Mesh since Mesh.vertices/Mesh.triangles allocate a new
    /// managed copy on every access.
    /// </summary>
    public static class MeshTriangleRaycaster {
        #region Pirvate Fields

        private const float Epsilon = 1e-6f;

        private struct MeshData {
            public Vector3[] Vertices;
            public int[] Triangles;
        }

        private static readonly Dictionary<Mesh, MeshData> Cache = new();

        #endregion

        #region Public API
        /// <summary>
        /// Raycasts a single mesh in world space. Callers should bounds-test first (e.g. via
        /// Renderer.bounds.IntersectRay) since this is O(triangle count) and skipping meshes the ray
        /// can't possibly hit is far cheaper than iterating their triangles.
        /// </summary>
        /// <param name="ray">World-space ray.</param>
        /// <param name="meshTransform">Transform used to map the mesh's local-space vertices into world space.</param>
        /// <param name="mesh">Mesh to test. Must have readable vertex data.</param>
        /// <param name="maxTriangleCount">Meshes with more triangles than this are skipped entirely (perf guard).</param>
        /// <param name="hit">The closest intersection, if any.</param>
        /// <returns>True if the ray intersects at least one triangle.</returns>
        public static bool Raycast(Ray ray, Transform meshTransform, Mesh mesh, int maxTriangleCount, out MeshRaycastHit hit) {
            hit = default;
            if (mesh == null || !mesh.isReadable) return false;
 
            MeshData data = GetOrCacheMeshData(mesh);
            if (data.Triangles.Length / 3 > maxTriangleCount) return false;
 
            Matrix4x4 localToWorld = meshTransform.localToWorldMatrix;
            float closestDistance = float.MaxValue;
            Vector3 closestNormal = Vector3.up;
            bool found = false;
 
            for (int i = 0; i < data.Triangles.Length; i += 3) {
                Vector3 v0 = localToWorld.MultiplyPoint3x4(data.Vertices[data.Triangles[i]]);
                Vector3 v1 = localToWorld.MultiplyPoint3x4(data.Vertices[data.Triangles[i + 1]]);
                Vector3 v2 = localToWorld.MultiplyPoint3x4(data.Vertices[data.Triangles[i + 2]]);
 
                if (!RayIntersectsTriangle(ray, v0, v1, v2, out float distance) || distance >= closestDistance) continue;
 
                closestDistance = distance;
                closestNormal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                found = true;
            }
 
            if (!found) return false;
 
            Vector3 point = ray.origin + ray.direction * closestDistance;
            hit = new MeshRaycastHit(meshTransform.gameObject, closestDistance, point, closestNormal);
            return true;
        }

        public static void InvalidateChache(Mesh mesh) => Cache.Remove(mesh);

        #endregion
        
        #region Private API

        private static MeshData GetOrCacheMeshData(Mesh mesh) {
            if (Cache.TryGetValue(mesh, out MeshData cached)) return cached;

            var data = new MeshData() {
                Vertices = mesh.vertices,
                Triangles = mesh.triangles,
            };

            Cache[mesh] = data;
            return data;
        }

        private static bool RayIntersectsTriangle(Ray ray, Vector3 v0, Vector3 v1, Vector3 v2, out float distance) {
            distance = 0f;
            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;
            Vector3 h = Vector3.Cross(ray.direction, edge2);
            float a = Vector3.Dot(edge1, h);
            
            if(a > -Epsilon && a < Epsilon) return false;

            float f = 1f / a;
            Vector3 s = ray.origin - v0;
            float u = f * Vector3.Dot(s, h);
            if(u < 0f || u > 1f) return false;

            Vector3 q = Vector3.Cross(s, edge1);
            float v = f * Vector3.Dot(ray.direction, q);
            if(v < 0f || u + v > 1f) return false;
            
            float t = f * Vector3.Dot(edge2, q);
            if (t <= Epsilon) return false;

            distance = t;
            return true;
        }
        #endregion
    }
}