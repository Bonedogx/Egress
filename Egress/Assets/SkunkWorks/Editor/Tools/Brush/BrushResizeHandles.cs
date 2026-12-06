using SkunkWorks.Booleans;
using SkunkWorks.Grid;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Brush {
    /// <summary>
    /// Scene handles for the selected brush: six face sliders (resize) and a position handle (move), all grid-snapped.
    /// One drag = one undo step. Booleans update on their own because BrushRebuilder watches brush bounds.
    /// </summary>
    internal static class BrushResizeHandles {
        private static readonly Vector3[] FaceDirections = {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };

        private static readonly Color AddColor = new(0.85f, 0.54f, 0.17f, 1f);
        private static readonly Color CutterColor = new(0.95f, 0.25f, 0.25f, 1f);
        private static readonly Color CollisionColor = new(0.3f, 0.6f, 1f, 1f);

        private static bool inGesture;
        private static int gestureGroup;

        public static void Draw() {
            Event e = Event.current;

            // Close the undo step when the mouse is released, whichever handle was being dragged.
            if (inGesture && e.rawType == EventType.MouseUp) EndGesture();

            if (!BrushResizer.TryGetResizable(Selection.activeGameObject, out SkunkBrush brush, out ProBuilderMesh mesh)) return;

            SkunkWorksSettings settings = SkunkWorksSettings.instance;
            Bounds bounds = BrushBounds.World(brush);
            Color previousColor = Handles.color;
            Handles.color = brush.Operation == BrushOperation.Subtract ? CutterColor
                : brush.Role == BrushRole.CollisionOnly ? CollisionColor : AddColor;

            if (e.type == EventType.Repaint) {
                Handles.DrawWireCube(bounds.center, bounds.size);
                Handles.Label(bounds.center + Vector3.up * (bounds.extents.y + 0.2f),
                    $"{GridMath.Format(bounds.size.x)} x {GridMath.Format(bounds.size.y)} x {GridMath.Format(bounds.size.z)}");
            }

            if (!DoFaceHandles(mesh, bounds, settings)) DoMoveHandle(mesh, bounds, settings);

            Handles.color = previousColor;
        }

        public static void EndGesture() {
            if (!inGesture) return;
            inGesture = false;
            Undo.CollapseUndoOperations(gestureGroup);
        }

        #region Handles
        /// <returns>True if a face handle changed the brush this event (so the move handle is skipped for this event).</returns>
        private static bool DoFaceHandles(ProBuilderMesh mesh, Bounds bounds, SkunkWorksSettings settings) {
            for (int i = 0; i < FaceDirections.Length; i++) {
                Vector3 direction = FaceDirections[i];
                int axis = i / 2;
                bool positive = i % 2 == 0;

                Vector3 handlePosition = bounds.center + Vector3.Scale(direction, bounds.extents);
                float size = UnityEditor.HandleUtility.GetHandleSize(handlePosition) * 0.07f;

                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.Slider(handlePosition, direction, size, Handles.CubeHandleCap, 0f);
                if (!EditorGUI.EndChangeCheck()) continue;

                Bounds resized = ResizeFace(bounds, axis, positive, settings.SnapValue(moved[axis]), MinSize(settings));
                if (resized.min == bounds.min && resized.max == bounds.max) return true;

                BeginGesture(mesh, "Resize Brush");
                BrushResizer.Apply(mesh, bounds, resized);
                return true;
            }

            return false;
        }

        private static void DoMoveHandle(ProBuilderMesh mesh, Bounds bounds, SkunkWorksSettings settings) {
            EditorGUI.BeginChangeCheck();
            Vector3 newCenter = Handles.PositionHandle(bounds.center, Quaternion.identity);
            if (!EditorGUI.EndChangeCheck()) return;

            Vector3 delta = newCenter - bounds.center;
            Vector3 shift = Vector3.zero;

            // Snap the brush's min corner, and only on axes the handle actually moved, so untouched axes never jump.
            for (int axis = 0; axis < 3; axis++) {
                if (Mathf.Approximately(delta[axis], 0f)) continue;
                shift[axis] = settings.SnapValue(bounds.min[axis] + delta[axis]) - bounds.min[axis];
            }

            if (shift == Vector3.zero) return;

            BeginGesture(mesh, "Move Brush");
            mesh.transform.position += shift;
        }
        #endregion

        #region Helpers
        private static Bounds ResizeFace(Bounds bounds, int axis, bool positive, float coordinate, float minSize) {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;

            if (positive) max[axis] = Mathf.Max(coordinate, min[axis] + minSize);
            else min[axis] = Mathf.Min(coordinate, max[axis] - minSize);

            var result = new Bounds();
            result.SetMinMax(min, max);
            return result;
        }

        private static float MinSize(SkunkWorksSettings settings) => settings.SnapEnabled ? settings.GridSize : 0.01f;

        /// <summary>Opens one undo group per drag and records everything the edit touches (transform, ProBuilder data, Unity mesh).</summary>
        private static void BeginGesture(ProBuilderMesh mesh, string label) {
            if (!inGesture) {
                Undo.IncrementCurrentGroup();
                gestureGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(label);
                inGesture = true;
            }

            Mesh unityMesh = mesh.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            if (unityMesh != null) Undo.RecordObjects(new UnityEngine.Object[] { mesh, mesh.transform, unityMesh }, label);
            else Undo.RecordObjects(new UnityEngine.Object[] { mesh, mesh.transform }, label);
        }
        #endregion
    }
}
