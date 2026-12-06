using System.Linq;
using SkunkWorks.Runtime;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Brush {
    /// <summary>
    /// Resizes a brush by scaling its mesh within its bounding box (Hammer-style bounds resize). Works for boxes and for
    /// ProBuilder-edited meshes alike, and keeps UVs, materials and face data. The object's pivot/transform is untouched.
    /// </summary>
    internal static class BrushResizer {
        /// <summary>Only unrotated, unscaled brushes can be resized, so world axes line up with local axes.</summary>
        public static bool TryGetResizable(GameObject go, out SkunkBrush brush, out ProBuilderMesh mesh) {
            brush = null;
            mesh = null;

            if (go == null || !go.TryGetComponent(out brush) || !go.TryGetComponent(out mesh)) return false;

            Transform t = go.transform;
            return Quaternion.Angle(t.rotation, Quaternion.identity) < 0.01f &&
                   (t.lossyScale - Vector3.one).sqrMagnitude < 0.000001f;
        }

        public static void Apply(ProBuilderMesh mesh, Bounds oldWorld, Bounds newWorld) {
            Vector3 origin = mesh.transform.position;
            Vector3 oldMin = oldWorld.min - origin;
            Vector3 oldSize = oldWorld.size;
            Vector3 newMin = newWorld.min - origin;
            Vector3 newSize = newWorld.size;

            Vector3[] positions = mesh.positions.ToArray();
            for (int i = 0; i < positions.Length; i++) {
                Vector3 p = positions[i];
                p.x = Remap(p.x, oldMin.x, oldSize.x, newMin.x, newSize.x);
                p.y = Remap(p.y, oldMin.y, oldSize.y, newMin.y, newSize.y);
                p.z = Remap(p.z, oldMin.z, oldSize.z, newMin.z, newSize.z);
                positions[i] = p;
            }

            mesh.positions = positions;
            mesh.ToMesh();
            mesh.Refresh();
            if (mesh.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) filter.sharedMesh.RecalculateBounds();
        }

        private static float Remap(float value, float oldMin, float oldSize, float newMin, float newSize) =>
            oldSize < 0.000001f ? value : newMin + (value - oldMin) / oldSize * newSize;
    }
}
