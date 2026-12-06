using SkunkWorks.Booleans;
using SkunkWorks.Core;
using SkunkWorks.Grid;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools.Brush {
    /// <summary>
    /// Hammer-style plane clip. Select brushes first (Select mode), then drag a line on the grid to define a vertical
    /// clip plane, move the mouse to the side you want removed, and click. The clip is a Subtract brush that targets only
    /// the selected solids, so it stays non-destructive: move, resize or delete it later and the solid follows.
    /// </summary>
    public sealed class ClipMode : IToolMode, ISceneInputHandler, ISceneGizmoRenderer, IInteractiveMode {
        public const string ModeId = "skunkworks.clip";

        private enum Phase { Idle, DraggingLine, ChoosingSide }

        private const float MinLength = 0.001f;
        private const float Margin = 0.5f;
        private const float GuideLength = 200f;

        private static readonly Color ClipColor = new(0.35f, 0.85f, 1f, 1f);
        private static readonly Color RemovedColor = new(0.95f, 0.25f, 0.25f, 0.14f);

        private readonly IBrushFactory factory = new BoxBrushFactory();

        private Phase phase;
        private Vector3 lineStart;
        private Vector3 lineEnd;
        private float planeY;
        private bool removePositiveSide;
        private Vector3 hoverPoint;
        private bool hasHover;

        public string Id => ModeId;
        public string DisplayName => "Clip";
        public string Tooltip => "Select brushes first. Drag a line on the grid, move to the side to remove, click.";
        public int Order => 20;

        public bool HasPendingAction => phase != Phase.Idle;

        public void OnEnter() => Reset();
        public void OnExit() => Reset();

        #region Input
        public void HandleInput(SceneView sceneView, Event e) {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            sceneView.wantsMouseMove = true;

            switch (e.type) {
                case EventType.Layout:
                    HandleUtility.AddDefaultControl(controlId);
                    break;

                case EventType.MouseMove:
                    if (phase == Phase.ChoosingSide) UpdateSide(e.mousePosition);
                    else if (phase == Phase.Idle) UpdateHover(e.mousePosition);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    OnMouseDown(e, controlId);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDrag when phase == Phase.DraggingLine && GUIUtility.hotControl == controlId:
                    if (ScenePointer.TryGroundPoint(e.mousePosition, planeY, out Vector3 dragPoint)) lineEnd = SnapToGround(dragPoint);
                    e.Use();
                    sceneView.Repaint();
                    break;

                case EventType.MouseUp when phase == Phase.DraggingLine && GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    e.Use();
                    if (Direction(out _)) {
                        phase = Phase.ChoosingSide;
                        UpdateSide(e.mousePosition);
                    }
                    else {
                        Reset();
                    }

                    sceneView.Repaint();
                    break;
            }
        }

        private void OnMouseDown(Event e, int controlId) {
            if (phase == Phase.Idle) {
                if (BrushSelection.GetSelectedSolids().Count == 0) {
                    SkunkLog.Info("Clip needs selected brushes. Switch to Select mode, pick the brush(es), then come back to Clip.");
                    return;
                }

                float plane = SkunkWorksSettings.instance.PlaneHeight;
                if (!ScenePointer.TryGroundPoint(e.mousePosition, plane, out Vector3 point)) return;

                planeY = plane;
                lineStart = lineEnd = SnapToGround(point);
                phase = Phase.DraggingLine;
                GUIUtility.hotControl = controlId;
                e.Use();
            }
            else if (phase == Phase.ChoosingSide) {
                UpdateSide(e.mousePosition);
                Commit();
                e.Use();
            }
        }
        #endregion

        #region Rendering
        public void DrawGizmos(SceneView sceneView) {
            Handles.color = ClipColor;

            switch (phase) {
                case Phase.Idle:
                    if (hasHover) DrawCursor(hoverPoint);
                    if (BrushSelection.GetSelectedSolids().Count == 0) DrawHint("Clip: select brush(es) in Select mode first.");
                    break;

                case Phase.DraggingLine:
                    DrawGuide();
                    break;

                case Phase.ChoosingSide:
                    DrawGuide();
                    DrawRemovedSide();
                    break;
            }
        }

        private void DrawGuide() {
            Direction(out Vector3 direction);
            Handles.DrawLine(lineStart - direction * GuideLength, lineStart + direction * GuideLength);
            Handles.DrawWireDisc(lineStart, Vector3.up, 0.15f);
            Handles.DrawWireDisc(lineEnd, Vector3.up, 0.15f);
        }

        private void DrawRemovedSide() {
            Direction(out Vector3 direction);
            Vector3 normal = SideNormal(direction);
            Vector3 a = lineStart - direction * GuideLength;
            Vector3 b = lineStart + direction * GuideLength;
            Handles.DrawSolidRectangleWithOutline(
                new[] { a, b, b + normal * GuideLength, a + normal * GuideLength }, RemovedColor, Color.clear);
        }

        private static void DrawCursor(Vector3 point) {
            float size = HandleUtility.GetHandleSize(point) * 0.12f;
            Handles.DrawLine(point + Vector3.left * size, point + Vector3.right * size);
            Handles.DrawLine(point + Vector3.back * size, point + Vector3.forward * size);
        }

        private static void DrawHint(string text) {
            Handles.BeginGUI();
            GUI.Label(new Rect(12f, 50f, 420f, 20f), text, EditorStyles.boldLabel);
            Handles.EndGUI();
        }
        #endregion

        #region Pending action (Esc)
        public void Cancel() {
            if (phase == Phase.Idle) return;
            Reset();
            SceneView.RepaintAll();
        }

        public void Confirm() {
            if (phase != Phase.ChoosingSide) return;
            Commit();
            SceneView.RepaintAll();
        }
        #endregion

        #region Clip logic
        private void Commit() {
            var solids = BrushSelection.GetSelectedSolids();
            if (solids.Count == 0 || !Direction(out Vector3 direction)) {
                Reset();
                return;
            }

            Vector3 normal = SideNormal(direction);

            Bounds union = BrushBounds.World(solids[0]);
            for (int i = 1; i < solids.Count; i++) union.Encapsulate(BrushBounds.World(solids[i]));

            // Measure the selection against the clip plane: along the line (d) and out toward the removed side (n).
            float dMin = float.MaxValue, dMax = float.MinValue, nMax = float.MinValue;
            for (int i = 0; i < 8; i++) {
                var corner = new Vector3(
                    (i & 1) == 0 ? union.min.x : union.max.x,
                    (i & 2) == 0 ? union.min.y : union.max.y,
                    (i & 4) == 0 ? union.min.z : union.max.z);
                Vector3 relative = corner - lineStart;
                float d = Vector3.Dot(relative, direction);
                float n = Vector3.Dot(relative, normal);
                dMin = Mathf.Min(dMin, d);
                dMax = Mathf.Max(dMax, d);
                nMax = Mathf.Max(nMax, n);
            }

            if (nMax <= MinLength) {
                SkunkLog.Info("That clip plane doesn't cut through the selected brush(es). Try the other side.");
                Reset();
                return;
            }

            // A box that starts exactly on the plane and covers everything on the removed side (plus a margin).
            var size = new Vector3(dMax - dMin + 2f * Margin, union.size.y + 2f * Margin, nMax + Margin);
            Vector3 center = lineStart + direction * ((dMin + dMax) * 0.5f) + normal * (size.z * 0.5f);
            center.y = union.center.y;

            BrushCommitter.Commit(factory, new Bounds(center, size), BrushOperation.Subtract,
                Quaternion.LookRotation(normal, Vector3.up), solids, "Clip");
            Reset();
        }

        private bool Direction(out Vector3 direction) {
            Vector3 flat = lineEnd - lineStart;
            flat.y = 0f;
            bool valid = flat.sqrMagnitude > MinLength * MinLength;
            direction = valid ? flat.normalized : Vector3.right;
            return valid;
        }

        private Vector3 SideNormal(Vector3 direction) =>
            Vector3.Cross(direction, Vector3.up).normalized * (removePositiveSide ? 1f : -1f);

        private void UpdateSide(Vector2 mousePosition) {
            if (!ScenePointer.TryGroundPoint(mousePosition, planeY, out Vector3 point)) return;
            Direction(out Vector3 direction);
            removePositiveSide = Vector3.Dot(point - lineStart, Vector3.Cross(direction, Vector3.up)) > 0f;
        }

        private void UpdateHover(Vector2 mousePosition) {
            hasHover = ScenePointer.TryGroundPoint(mousePosition, SkunkWorksSettings.instance.PlaneHeight, out Vector3 point);
            if (hasHover) hoverPoint = SnapToGround(point, SkunkWorksSettings.instance.PlaneHeight);
        }

        private Vector3 SnapToGround(Vector3 point) => SnapToGround(point, planeY);

        private static Vector3 SnapToGround(Vector3 point, float y) {
            Vector3 snapped = SkunkWorksSettings.instance.Snap(point);
            snapped.y = y;
            return snapped;
        }

        private void Reset() {
            phase = Phase.Idle;
            hasHover = false;
            if (GUIUtility.hotControl != 0) GUIUtility.hotControl = 0;
        }
        #endregion
    }
}
