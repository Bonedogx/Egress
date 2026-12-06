using SkunkWorks.Booleans;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkunkWorks.Tools.Brush {
    internal readonly struct FaceHit {
        public readonly SkunkBrush Solid;
        public readonly Vector3 Point;
        public readonly Vector3 Normal; // Snapped to the nearest world axis.

        public FaceHit(SkunkBrush solid, Vector3 point, Vector3 normal) {
            Solid = solid;
            Point = point;
            Normal = normal;
        }
    }

    /// <summary>Finds the solid and face axis under the cursor. Must be called from inside a Scene view GUI event.</summary>
    internal static class BrushPicker {
        private const float BoundsPadding = 0.02f;

        public static bool TryPickFace(Vector2 mousePosition, out FaceHit hit) {
            hit = default;

            if (!UnityEditor.HandleUtility.PlaceObject(mousePosition, out Vector3 point, out Vector3 normal)) return false;

            SkunkBrush best = null;
            float bestVolume = float.MaxValue;

            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush == null || brush.Operation != BrushOperation.Add) continue;
                if (SceneVisibilityManager.instance.IsHidden(brush.gameObject)) continue; // Hidden by a visgroup.

                Bounds bounds = BrushBounds.World(brush);
                bounds.Expand(BoundsPadding);
                if (!bounds.Contains(point)) continue;

                float volume = bounds.size.x * bounds.size.y * bounds.size.z;
                if (volume < bestVolume) {
                    bestVolume = volume;
                    best = brush;
                    
                }
            }

            if (best == null) return false;

            hit = new FaceHit(best, point, SnapToAxis(normal));
            return true;
        }

        public static int AxisIndex(Vector3 axisNormal) {
            Vector3 a = new(Mathf.Abs(axisNormal.x), Mathf.Abs(axisNormal.y), Mathf.Abs(axisNormal.z));
            return a.x >= a.y && a.x >= a.z ? 0 : a.y >= a.z ? 1 : 2;
        }

        private static Vector3 SnapToAxis(Vector3 normal) {
            int axis = AxisIndex(normal);
            var result = Vector3.zero;
            result[axis] = normal[axis] >= 0f ? 1f : -1f;
            return result;
        }
    }
}