using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Audio.Zones {
    /// <summary>
    /// Scene view interaction for Drawing Mode.
    /// Click empty space: add a point (Freehand: hold and drag to lay a trail).
    /// Click on a line: insert a point there. Click a point: select it; drag to move it.
    /// Delete/Backspace removes the selected point. Esc leaves Drawing Mode. Ctrl+Z / Ctrl+Y undo/redo.
    /// </summary>
    internal sealed class AudioZoneDrawTool {
        private enum Interaction { None, DraggingPoint, Stroke }

        private const int PointHint = 0x5A503031;
        private const int SegmentHint = 0x5A533031;
        private const float PointRadiusScale = 0.08f;

        private static readonly Color LineColor = new(0.4f, 0.85f, 1f, 1f);
        private static readonly Color SelectedColor = new(1f, 0.6f, 0.15f, 1f);

        private readonly List<Vector3> world = new();
        private readonly List<int> pointIds = new();
        private readonly List<int> segmentIds = new();

        // Per-call context, set at the top of OnSceneGUI so the handlers don't need long parameter lists.
        private SerializedObject serialized;
        private AudioZonePointList points;
        private Transform excludeRoot;
        private Transform zone;
        private int defaultId;
        private bool connected;
        private bool loop;

        private Interaction interaction;
        private int dragIndex;
        private int undoGroup;
        private Vector3 lastStrokePoint;
        private bool hasPreview;
        private Vector3 previewPoint;

        public int SelectedIndex { get; private set; } = -1;

        /// <summary>Raised after any edit so the inspector can repaint.</summary>
        public event Action PointsChanged;

        public void Reset() {
            interaction = Interaction.None;
            SelectedIndex = -1;
            hasPreview = false;
        }

        /// <param name="connected">True when points form a path/shape (Shape mode); false for independent points (Multi-Emitter).</param>
        /// <returns>True when the user asked to leave Drawing Mode.</returns>
        public bool OnSceneGUI(SceneView sceneView, SerializedObject serializedObject, AudioZonePointList pointList,
            bool connected, bool closed, Transform zoneTransform, Transform excludeRoot) {
            Event e = Event.current;
            sceneView.wantsMouseMove = true;

            serialized = serializedObject;
            points = pointList;
            this.excludeRoot = excludeRoot;
            zone = zoneTransform;
            this.connected = connected;

            world.Clear();
            for (int i = 0; i < points.Count; i++) world.Add(points.GetWorld(i));
            int count = world.Count;
            loop = connected && closed && count >= 3;
            int segmentCount = !connected || count < 2 ? 0 : (loop ? count : count - 1);
            if (SelectedIndex >= count) SelectedIndex = -1;

            defaultId = GUIUtility.GetControlID(FocusType.Passive);
            pointIds.Clear();
            segmentIds.Clear();
            for (int i = 0; i < count; i++) pointIds.Add(GUIUtility.GetControlID(PointHint, FocusType.Passive));
            for (int s = 0; s < segmentCount; s++) segmentIds.Add(GUIUtility.GetControlID(SegmentHint, FocusType.Passive));

            switch (e.type) {
                case EventType.Layout:
                    RegisterControls();
                    break;
                case EventType.MouseMove:
                    hasPreview = Pick(e.mousePosition, FallbackHeight(), out previewPoint);
                    sceneView.Repaint();
                    break;
                case EventType.MouseDown when e.button == 0 && !e.alt:
                    OnMouseDown(e);
                    break;
                case EventType.MouseDrag when interaction != Interaction.None:
                    OnMouseDrag(e);
                    break;
                case EventType.MouseUp when interaction != Interaction.None && e.button == 0:
                    GUIUtility.hotControl = 0;
                    EndUndo();
                    interaction = Interaction.None;
                    e.Use();
                    break;
                case EventType.KeyDown:
                    return OnKeyDown(e);
                case EventType.Repaint:
                    Draw();
                    break;
            }

            return false;
        }

        #region Controls
        private void RegisterControls() {
            for (int i = 0; i < world.Count; i++) {
                HandleUtility.AddControl(pointIds[i], HandleUtility.DistanceToCircle(world[i], PointRadius(world[i])));
            }

            for (int s = 0; s < segmentIds.Count; s++) {
                SegmentEnds(s, out Vector3 a, out Vector3 b);
                HandleUtility.AddControl(segmentIds[s], HandleUtility.DistanceToLine(a, b));
            }

            HandleUtility.AddDefaultControl(defaultId);
        }

        private void SegmentEnds(int segment, out Vector3 a, out Vector3 b) {
            a = world[segment];
            b = world[(segment + 1) % world.Count];
        }

        private static float PointRadius(Vector3 position) => HandleUtility.GetHandleSize(position) * PointRadiusScale;
        #endregion

        #region Input
        private void OnMouseDown(Event e) {
            int nearest = HandleUtility.nearestControl;

            int pointIndex = pointIds.IndexOf(nearest);
            if (pointIndex >= 0) {
                BeginPointDrag(pointIndex);
                e.Use();
                return;
            }

            int segmentIndex = segmentIds.IndexOf(nearest);
            if (segmentIndex >= 0 && !AudioZoneDrawSettings.FreehandMode) {
                InsertOnSegment(segmentIndex);
                e.Use();
                return;
            }

            if (nearest == defaultId || segmentIndex >= 0) {
                BeginStroke(e.mousePosition);
                e.Use();
            }
        }

        private void OnMouseDrag(Event e) {
            if (interaction == Interaction.DraggingPoint) {
                if (dragIndex < world.Count && Pick(e.mousePosition, world[dragIndex].y, out Vector3 moved)) {
                    points.SetWorld(dragIndex, moved);
                    Commit();
                }
            } else if (AudioZoneDrawSettings.FreehandMode && Pick(e.mousePosition, lastStrokePoint.y, out Vector3 next) &&
                       Vector3.Distance(lastStrokePoint, next) >= AudioZoneDrawSettings.FreehandSpacing) {
                SelectedIndex = points.Add(next);
                lastStrokePoint = next;
                Commit();
            }

            e.Use();
        }

        private bool OnKeyDown(Event e) {
            switch (e.keyCode) {
                case KeyCode.Escape:
                    e.Use();
                    return true;
                case KeyCode.Delete:
                case KeyCode.Backspace:
                    // Always consumed while drawing, so Delete can never remove the zone GameObject itself.
                    if (interaction == Interaction.None && SelectedIndex >= 0 && SelectedIndex < points.Count) {
                        BeginUndo("Delete Audio Zone Point");
                        points.RemoveAt(SelectedIndex);
                        SelectedIndex = -1;
                        Commit();
                        EndUndo();
                    }

                    e.Use();
                    break;
            }

            return false;
        }
        #endregion

        #region Edits
        private void BeginPointDrag(int index) {
            BeginUndo("Move Audio Zone Point");
            SelectedIndex = index;
            dragIndex = index;
            interaction = Interaction.DraggingPoint;
            GUIUtility.hotControl = pointIds[index];
        }

        private void InsertOnSegment(int segment) {
            SegmentEnds(segment, out Vector3 a, out Vector3 b);
            Vector3 position = HandleUtility.ClosestPointToPolyLine(a, b);

            BeginUndo("Insert Audio Zone Point");
            SelectedIndex = points.Insert(segment + 1, position);
            Commit();
            EndUndo();
        }

        private void BeginStroke(Vector2 mouse) {
            if (!Pick(mouse, FallbackHeight(), out Vector3 point)) return;

            BeginUndo("Draw Audio Zone Point");
            SelectedIndex = points.Add(point);
            lastStrokePoint = point;
            interaction = Interaction.Stroke;
            GUIUtility.hotControl = defaultId;
            Commit();
        }

        private void Commit() {
            serialized.ApplyModifiedProperties();
            PointsChanged?.Invoke();
            SceneView.RepaintAll();
        }

        private void BeginUndo(string name) {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(name);
            undoGroup = Undo.GetCurrentGroup();
        }

        // A drag or stroke is many serialized edits; collapse them so one Ctrl+Z undoes the whole gesture.
        private void EndUndo() => Undo.CollapseUndoOperations(undoGroup);

        private float FallbackHeight() => world.Count > 0 ? world[world.Count - 1].y : zone.position.y;

        private bool Pick(Vector2 mouse, float fallbackHeight, out Vector3 point) =>
            AudioZoneSurfacePicker.TryPick(mouse, excludeRoot, fallbackHeight, out point);
        #endregion

        #region Drawing
        private void Draw() {
            Color previous = Handles.color;
            bool idle = GUIUtility.hotControl == 0;
            int nearest = HandleUtility.nearestControl;

            for (int s = 0; s < segmentIds.Count; s++) {
                SegmentEnds(s, out Vector3 a, out Vector3 b);
                Handles.color = idle && nearest == segmentIds[s] ? Color.white : LineColor;
                Handles.DrawAAPolyLine(3f, a, b);
            }

            for (int i = 0; i < world.Count; i++) {
                bool hovered = idle && nearest == pointIds[i];
                Handles.color = i == SelectedIndex ? SelectedColor : hovered ? Color.white : LineColor;
                Handles.SphereHandleCap(pointIds[i], world[i], Quaternion.identity, PointRadius(world[i]) * 2f, EventType.Repaint);
            }

            if (idle && hasPreview && nearest == defaultId) {
                Handles.color = new Color(LineColor.r, LineColor.g, LineColor.b, 0.7f);
                Handles.DrawWireDisc(previewPoint, Vector3.up, PointRadius(previewPoint) * 1.5f);
                if (connected && world.Count > 0) Handles.DrawDottedLine(world[world.Count - 1], previewPoint, 4f);
            }

            Handles.color = previous;
        }
        #endregion
    }
}