using SkunkWorks.Booleans;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Surface {
    internal readonly struct FacePick {
        public readonly SkunkBrush Brush;
        public readonly ProBuilderMesh Mesh;
        public readonly Face Face;
        public readonly Vector3 Point;

        public FacePick(SkunkBrush brush, ProBuilderMesh mesh, Face face, Vector3 point) {
            Brush = brush;
            Mesh = mesh;
            Face = face;
            Point = point;
        }
    }

    /// <summary>
    /// Finds the ProBuilder face under a ray by testing the triangles of every brush whose raw mesh is currently visible.
    /// A cut solid that isn't selected shows its generated cut mesh instead, so select it first (its raw mesh is shown while selected).
    /// </summary>
    internal static class FacePicker {
        public static bool TryPick(Ray worldRay, out FacePick pick) {
            pick = default;
            float bestDistance = float.MaxValue;

            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush == null || brush.Operation != BrushOperation.Add) continue;
                if (!brush.TryGetComponent(out ProBuilderMesh mesh) || !brush.TryGetComponent(out MeshRenderer meshRenderer)) continue;
                if (!meshRenderer.enabled) continue; // Raw mesh is hidden behind a cut: nothing visible to pick.
                if (SceneVisibilityManager.instance.IsHidden(brush.gameObject)) continue; // Hidden by a visgroup.
                if (!BrushBounds.World(brush).IntersectRay(worldRay, out _)) continue;

                Transform t = mesh.transform;
                var localRay = new Ray(t.InverseTransformPoint(worldRay.origin), t.InverseTransformDirection(worldRay.direction));
                var positions = mesh.positions;
                var faces = mesh.faces;

                for (int f = 0; f < faces.Count; f++) {
                    Face face = faces[f];
                    var indexes = face.indexes;

                    for (int i = 0; i + 2 < indexes.Count; i += 3) {
                        if (!RayTriangle(localRay, positions[indexes[i]], positions[indexes[i + 1]], positions[indexes[i + 2]], out float hitT)) continue;

                        Vector3 worldPoint = t.TransformPoint(localRay.origin + localRay.direction * hitT);
                        float distance = Vector3.Distance(worldRay.origin, worldPoint);
                        if (distance >= bestDistance) continue;

                        bestDistance = distance;
                        pick = new FacePick(brush, mesh, face, worldPoint);
                    }
                }
            }

            return bestDistance < float.MaxValue;
        }

        // Moller-Trumbore, two-sided.
        private static bool RayTriangle(Ray ray, Vector3 v0, Vector3 v1, Vector3 v2, out float t) {
            t = 0f;
            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;
            Vector3 h = Vector3.Cross(ray.direction, edge2);
            float a = Vector3.Dot(edge1, h);
            if (a > -1e-7f && a < 1e-7f) return false;

            float f = 1f / a;
            Vector3 s = ray.origin - v0;
            float u = f * Vector3.Dot(s, h);
            if (u < 0f || u > 1f) return false;

            Vector3 q = Vector3.Cross(s, edge1);
            float v = f * Vector3.Dot(ray.direction, q);
            if (v < 0f || u + v > 1f) return false;

            t = f * Vector3.Dot(edge2, q);
            return t > 1e-6f;
        }
    }
}