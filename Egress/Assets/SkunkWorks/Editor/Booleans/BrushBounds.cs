using SkunkWorks.Runtime;
using UnityEngine;

namespace SkunkWorks.Booleans {
    internal static class BrushBounds {
        private const float Epsilon = 0.0001f;

        /// <summary>World-space AABB of the brush's own (uncut) mesh.</summary>
        public static Bounds World(SkunkBrush brush) {
            if (!brush.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) {
                return new Bounds(brush.transform.position, Vector3.zero);
            }

            Bounds local = filter.sharedMesh.bounds;
            Matrix4x4 matrix = brush.transform.localToWorldMatrix;
            Vector3 min = local.min;
            Vector3 max = local.max;

            var result = new Bounds(matrix.MultiplyPoint3x4(min), Vector3.zero);
            for (int i = 1; i < 8; i++) {
                var corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                result.Encapsulate(matrix.MultiplyPoint3x4(corner));
            }

            return result;
        }

        /// <summary>True only for real volume overlap - boxes that merely touch faces don't count.</summary>
        public static bool Overlaps(Bounds a, Bounds b) =>
            a.min.x < b.max.x - Epsilon && b.min.x < a.max.x - Epsilon &&
            a.min.y < b.max.y - Epsilon && b.min.y < a.max.y - Epsilon &&
            a.min.z < b.max.z - Epsilon && b.min.z < a.max.z - Epsilon;
    }
}
