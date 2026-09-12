using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.SmartMouse {
    /// <summary>
    /// One-shot align/distribute operations on the current selection - no dragging, no simulation,
    /// just an immediate reposition along a single axis. Uses each object's Renderer bounds where
    /// available (falling back to a zero-size bounds at its own position), so results account for
    /// actual object size rather than only pivot position.
    /// </summary>
    public static class SmartMouseAlignDistribute {
        #region Public Types
        public enum AlignMode { Min, Center, Max }
        #endregion

        #region Public API | Align
        /// <summary>
        /// Moves every selected transform along <paramref name="axis"/> (0=X, 1=Y, 2=Z) so its own
        /// bounds Min/Center/Max lines up with the same value across the whole selection - the
        /// Figma/PowerPoint style of "align to the selection", not "align to the active object".
        /// </summary>
        public static void Align(Transform[] selection, int axis, AlignMode mode) {
            if (selection == null || selection.Length < 2) return;

            Undo.RecordObjects(selection, "Smart Mouse Align");

            float target = ComputeGroupTargetValue(selection, axis, mode);
            foreach (Transform t in selection) {
                if (t == null) continue;
                MoveToAxisValue(t, axis, mode, target);
            }
        }
        #endregion

        #region Public API | Distribute
        /// <summary>
        /// Evenly spaces the selection along <paramref name="axis"/> between its two outermost members,
        /// which stay fixed. <paramref name="useBoundsEdges"/> chooses between equal gaps between object
        /// bounds (accounts for size) or equal spacing between pivots/centers (ignores size).
        /// Needs at least 3 selected objects - with only 2, there's nothing "in between" to redistribute.
        /// </summary>
        public static void Distribute(Transform[] selection, int axis, bool useBoundsEdges) {
            if (selection == null || selection.Length < 3) return;

            var sorted = new List<Transform>(selection);
            sorted.RemoveAll(static t => t == null);
            if (sorted.Count < 3) return;

            Undo.RecordObjects(sorted.ToArray(), "Smart Mouse Distribute");
            sorted.Sort((a, b) => GetWorldBounds(a).center[axis].CompareTo(GetWorldBounds(b).center[axis]));

            if (useBoundsEdges) DistributeByEdges(sorted, axis);
            else DistributeByCenters(sorted, axis);
        }
        #endregion

        #region Private API | Distribute Strategies
        private static void DistributeByCenters(List<Transform> sorted, int axis) {
            float firstCenter = GetWorldBounds(sorted[0]).center[axis];
            float lastCenter = GetWorldBounds(sorted[^1]).center[axis];
            float step = (lastCenter - firstCenter) / (sorted.Count - 1);

            for (int i = 1; i < sorted.Count - 1; i++) {
                MoveToAxisValue(sorted[i], axis, AlignMode.Center, firstCenter + step * i);
            }
        }

        // "Equal gaps" method: keeps the first object's min edge and last object's max edge fixed,
        // then spaces the empty gaps between every object's bounds evenly.
        private static void DistributeByEdges(List<Transform> sorted, int axis) {
            float totalSpan = GetWorldBounds(sorted[^1]).max[axis] - GetWorldBounds(sorted[0]).min[axis];

            float totalObjectSize = 0f;
            foreach (Transform t in sorted) {
                Bounds b = GetWorldBounds(t);
                totalObjectSize += b.max[axis] - b.min[axis];
            }

            float gap = (totalSpan - totalObjectSize) / (sorted.Count - 1);
            float cursor = GetWorldBounds(sorted[0]).max[axis];

            for (int i = 1; i < sorted.Count - 1; i++) {
                cursor += gap;
                Bounds bounds = GetWorldBounds(sorted[i]);
                float size = bounds.max[axis] - bounds.min[axis];

                MoveToAxisValue(sorted[i], axis, AlignMode.Min, cursor);
                cursor += size;
            }
        }
        #endregion

        #region Private API | Shared Helpers
        private static float ComputeGroupTargetValue(Transform[] selection, int axis, AlignMode mode) {
            float min = float.MaxValue;
            float max = float.MinValue;

            foreach (Transform t in selection) {
                if (t == null) continue;
                Bounds b = GetWorldBounds(t);
                min = Mathf.Min(min, b.min[axis]);
                max = Mathf.Max(max, b.max[axis]);
            }

            return mode switch {
                AlignMode.Min => min,
                AlignMode.Max => max,
                _ => (min + max) * 0.5f
            };
        }

        private static void MoveToAxisValue(Transform t, int axis, AlignMode mode, float targetValue) {
            Bounds bounds = GetWorldBounds(t);
            float current = GetAxisValue(bounds, axis, mode);
            float delta = targetValue - current;

            Vector3 position = t.position;
            position[axis] += delta;
            t.position = position;
        }

        private static float GetAxisValue(Bounds bounds, int axis, AlignMode mode) => mode switch {
            AlignMode.Min => bounds.min[axis],
            AlignMode.Max => bounds.max[axis],
            _ => bounds.center[axis]
        };

        private static Bounds GetWorldBounds(Transform t) {
            return t.TryGetComponent(out Renderer renderer) ? renderer.bounds : new Bounds(t.position, Vector3.zero);
        }
        #endregion
    }
}