using SkunkWorks.Booleans;
using SkunkWorks.Core;
using SkunkWorks.Grid;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools.Brush {
    /// <summary>
    /// Face carving. Drag a rectangle on a brush face, release, then pull the mouse into the brush to cut a pocket
    /// (a Subtract brush targeting that solid - a door, window or recess) or out of it to extrude (a new Add brush).
    /// Click or press Enter to apply, Esc to cancel.
    /// </summary>
    public sealed class CarveMode : IToolMode, ISceneInputHandler, ISceneGizmoRenderer, IInteractiveMode {
        public const string ModeId = "skunkworks.carve";

        private enum Phase { Idle, DraggingRect, SettingDepth }

        private const float MinSize = 0.001f;
        private const float Overshoot = 0.02f; // Pockets poke slightly out of the face so the cut never leaves a coplanar skin.

        private static readonly Color ExtrudeColor = new(0.85f, 0.54f, 0.17f, 1f);
        private static readonly Color CarveColor = new(0.95f, 0.25f, 0.25f, 1f);

        private readonly IBrushFactory factory = new BoxBrushFactory();

        private Phase phase;
        private SkunkBrush solid;
        private Vector3 normal;
        private int axis;
        private float faceCoordinate;
        private Vector3 cornerA;
        private Vector3 cornerB;
        private float depth;

        private FaceHit hoverHit;
        private bool hasHover;

        public string Id => ModeId;
        public string DisplayName => "Carve";
        public string Tooltip => "Drag a rectangle on a brush face, then pull in to cut a pocket or out to extrude.";
        public int Order => 30;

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
                    if (phase == Phase.SettingDepth) UpdateDepth(sceneView, e.mousePosition);
                    else if (phase == Phase.Idle) hasHover = BrushPicker.TryPickFace(e.mousePosition, out hoverHit);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    OnMouseDown(sceneView, e, controlId);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDrag when phase == Phase.DraggingRect && GUIUtility.hotControl == controlId:
                    if (TryFacePoint(e.mousePosition, out Vector3 dragPoint)) cornerB = SnapOnFace(dragPoint);
                    e.Use();
                    sceneView.Repaint();
                    break;

                case EventType.MouseUp when phase == Phase.DraggingRect && GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    e.Use();
                    FinishRect();
                    sceneView.Repaint();
                    break;
            }
        }

        private void OnMouseDown(SceneView sceneView, Event e, int controlId) {
            if (phase == Phase.Idle) {
                if (!BrushPicker.TryPickFace(e.mousePosition, out FaceHit hit)) return;

                solid = hit.Solid;
                normal = hit.Normal;
                axis = BrushPicker.AxisIndex(normal);
                faceCoordinate = SkunkWorksSettings.instance.SnapValue(hit.Point[axis]);
                cornerA = cornerB = SnapOnFace(hit.Point);
                depth = 0f;
                phase = Phase.DraggingRect;
                GUIUtility.hotControl = controlId;
                e.Use();
            }
            else if (phase == Phase.SettingDepth) {
                UpdateDepth(sceneView, e.mousePosition);
                Commit();
                e.Use();
            }
        }
        #endregion

        #region Rendering
        public void DrawGizmos(SceneView sceneView) {
            switch (phase) {
                case Phase.Idle:
                    if (hasHover) DrawHover();
                    break;

                case Phase.DraggingRect:
                    Handles.color = CarveColor;
                    DrawRect();
                    break;

                case Phase.SettingDepth:
                    BuildBounds(out Bounds bounds, out bool carve);
                    Handles.color = carve ? CarveColor : ExtrudeColor;
                    DrawRect();
                    Handles.DrawWireCube(bounds.center, bounds.size);
                    Handles.Label(bounds.center + Vector3.up * (bounds.extents.y + 0.2f),
                        $"{(carve ? "Carve" : "Extrude")} {GridMath.Format(bounds.size.x)} x {GridMath.Format(bounds.size.y)} x {GridMath.Format(bounds.size.z)}");
                    break;
            }
        }

        private void DrawHover() {
            Handles.color = CarveColor;
            Vector3 point = hoverHit.Point;
            float size = HandleUtility.GetHandleSize(point) * 0.12f;
            Handles.DrawWireDisc(point, hoverHit.Normal, size);
            Handles.DrawLine(point, point + hoverHit.Normal * size * 3f);
        }

        private void DrawRect() {
            GetRect(out Vector3 min, out Vector3 max);
            int u = (axis + 1) % 3;
            int v = (axis + 2) % 3;

            Vector3 c0 = Corner(min[u], min[v], u, v);
            Vector3 c1 = Corner(max[u], min[v], u, v);
            Vector3 c2 = Corner(max[u], max[v], u, v);
            Vector3 c3 = Corner(min[u], max[v], u, v);

            Color color = Handles.color;
            Handles.DrawSolidRectangleWithOutline(new[] { c0, c1, c2, c3 }, new Color(color.r, color.g, color.b, 0.15f), color);
        }

        private Vector3 Corner(float uValue, float vValue, int u, int v) {
            var point = Vector3.zero;
            point[axis] = faceCoordinate;
            point[u] = uValue;
            point[v] = vValue;
            return point;
        }
        #endregion

        #region Pending action (Esc / Enter)
        public void Cancel() {
            if (phase == Phase.Idle) return;
            Reset();
            SceneView.RepaintAll();
        }

        public void Confirm() {
            if (phase != Phase.SettingDepth) return;
            Commit();
            SceneView.RepaintAll();
        }
        #endregion

        #region Carve logic
        private bool TryFacePoint(Vector2 mousePosition, out Vector3 point) {
            Vector3 origin = Vector3.zero;
            origin[axis] = faceCoordinate;

            Ray ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            var plane = new Plane(normal, origin);

            if (plane.Raycast(ray, out float distance)) {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }

        /// <summary>Snaps the two in-plane axes to the grid and pins the third to the face.</summary>
        private Vector3 SnapOnFace(Vector3 point) {
            Vector3 snapped = SkunkWorksSettings.instance.Snap(point);
            snapped[axis] = faceCoordinate;
            return snapped;
        }

        private void GetRect(out Vector3 min, out Vector3 max) {
            min = Vector3.Min(cornerA, cornerB);
            max = Vector3.Max(cornerA, cornerB);
        }

        private void FinishRect() {
            GetRect(out Vector3 min, out Vector3 max);
            int u = (axis + 1) % 3;
            int v = (axis + 2) % 3;

            if (max[u] - min[u] > MinSize && max[v] - min[v] > MinSize) {
                depth = 0f;
                phase = Phase.SettingDepth;
            }
            else {
                Reset();
            }
        }

        private void UpdateDepth(SceneView sceneView, Vector2 mousePosition) {
            GetRect(out Vector3 min, out Vector3 max);
            Vector3 anchor = (min + max) * 0.5f;

            if (ScenePointer.TryAxisOffset(mousePosition, sceneView, anchor, normal, out float offset)) {
                depth = SkunkWorksSettings.instance.SnapValue(offset);
            }
        }

        /// <summary>depth > 0 pulls out of the face (extrude, an Add brush); depth &lt;= 0 pushes in (carve, a Subtract brush). Zero defaults to one cell inward.</summary>
        private void BuildBounds(out Bounds bounds, out bool carve) {
            GetRect(out Vector3 min, out Vector3 max);

            float effectiveDepth = Mathf.Approximately(depth, 0f) ? -SkunkWorksSettings.instance.GridSize : depth;
            carve = effectiveDepth < 0f;
            float sign = normal[axis] > 0f ? 1f : -1f;

            float a;
            float b;
            if (carve) {
                a = faceCoordinate + sign * effectiveDepth;   // Deep end, inside the brush.
                b = faceCoordinate + sign * Overshoot;        // Just outside the face.
            }
            else {
                a = faceCoordinate;
                b = faceCoordinate + sign * effectiveDepth;
            }

            min[axis] = Mathf.Min(a, b);
            max[axis] = Mathf.Max(a, b);

            bounds = new Bounds();
            bounds.SetMinMax(min, max);
        }

        private void Commit() {
            if (solid == null) {
                Reset();
                return;
            }

            BuildBounds(out Bounds bounds, out bool carve);

            if (carve) {
                BrushCommitter.Commit(factory, bounds, BrushOperation.Subtract, null, new[] { solid }, "Carve");
            }
            else {
                BrushCommitter.Commit(factory, bounds, BrushOperation.Add, null, null, "Extrusion");
            }

            Reset();
        }

        private void Reset() {
            phase = Phase.Idle;
            solid = null;
            depth = 0f;
            hasHover = false;
            if (GUIUtility.hotControl != 0) GUIUtility.hotControl = 0;
        }
        #endregion
    }
}
