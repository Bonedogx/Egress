using SkunkWorks.Runtime;
using UnityEngine;

namespace SkunkWorks.Booleans {
    /// <summary>
    /// Keeps one MeshCollider on each colliding brush, matching what the brush actually looks like: the cut result when
    /// the solid has cutters, its own mesh otherwise. Trigger brushes get a convex trigger collider. Cutters and
    /// non-colliding brushes get none. A collider that isn't a MeshCollider (one you added yourself) is left alone.
    /// </summary>
    internal static class BrushColliders {
        public static void Apply(SkunkBrush brush, bool refresh) {
            GameObject go = brush.gameObject;
            bool isAdd = brush.Operation == BrushOperation.Add;
            bool isTrigger = isAdd && brush.Role == BrushRole.Trigger;
            bool wantsCollider = isAdd && (brush.Role != BrushRole.Geometry || brush.Collides);

            Collider existing = go.GetComponent<Collider>();
            if (existing != null && existing is not MeshCollider) return;

            var meshCollider = existing as MeshCollider;

            if (!wantsCollider) {
                if (meshCollider != null) Object.DestroyImmediate(meshCollider);
                return;
            }

            if (meshCollider == null) meshCollider = go.AddComponent<MeshCollider>();

            // Unity only allows trigger mesh colliders when they are convex.
            if (meshCollider.convex != isTrigger) meshCollider.convex = isTrigger;
            if (meshCollider.isTrigger != isTrigger) meshCollider.isTrigger = isTrigger;

            Mesh visible = VisibleMesh(brush);
            Mesh target = visible != null && visible.vertexCount > 0 ? visible : null;

            // Re-assigning forces PhysX to re-cook, which a mesh edited in place needs.
            if (refresh || meshCollider.sharedMesh != target) {
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = target;
            }
        }

        private static Mesh VisibleMesh(SkunkBrush brush) {
            foreach (Transform child in brush.transform) {
                if (child.TryGetComponent(out SkunkCutResult _) && child.TryGetComponent(out MeshFilter resultFilter)) {
                    return resultFilter.sharedMesh;
                }
            }

            return brush.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        }
    }
}