using SkunkWorks.Core;
using SkunkWorks.Grid;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools.Brush {
    /// <summary>
    /// Hammer-style block tool. Drag out a base on the grid, release, move the mouse to set the height, click to create.
    /// Esc cancels, Enter confirms (both via shortcuts, only live while a brush is in progress).
    /// </summary>
    public sealed class BrushMode : IToolMode, ISceneInputHandler, ISceneGizmoRenderer, IInteractiveMode {
        private enum Phase { Idle, DraggingBase, SettingHeight }

        private const float MinSize = 0.001f;

        private static readonly Color Accent = new(0.85f, 0.54f, 0.17f, 1f);
        private static readonly Color CutterColor = new(0.95f, 0.25f, 0.25f, 1f);
        private static readonly Color CollisionColor = new(0.3f, 0.6f, 1f, 1f);

        private static Color PreviewColor {
            get {
                SkunkWorksSettings settings = SkunkWorksSettings.instance;
                if (settings.NewBrushOperation == BrushOperation.Subtract) return CutterColor;
                return settings.NewBrushRole == BrushRole.CollisionOnly ? CollisionColor : Accent;
            }
        }

        private readonly IBrushFactory factory = new BoxBrushFactory();

        private Phase phase;
        private Vector3 baseStart;
        private Vector3 baseEnd;
        private float height;
        private float lockedPlaneY;
        private Vector3 hoverPoint;
        private bool hasHover;

        public const string ModeId = "skunkworks.brush";

        public string Id => ModeId;
        public string DisplayName => "Brush";
        public string Tooltip => "Drag a base on the grid, then click to set the height.";
        public int Order => 0;

        public bool HasPendingAction => phase != Phase.Idle;

        /// <summary>Follows the grid plane while idle, but stays fixed once a brush is started so changing the plane mid-draw can't tear it.</summary>
        private float PlaneY => phase == Phase.Idle ? SkunkWorksSettings.instance.PlaneHeight : lockedPlaneY;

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
                    OnMouseMove(sceneView, e);
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    OnMouseDown(sceneView, e, controlId);
                    break;

                case EventType.MouseDrag when phase == Phase.DraggingBase && GUIUtility.hotControl == controlId:
                    if (ScenePointer.TryGroundPoint(e.mousePosition, PlaneY, out Vector3 dragPoint)) {
                        baseEnd = SnapToGround(dragPoint);
                    }

                    e.Use();
                    sceneView.Repaint();
                    break;

                case EventType.MouseUp when phase == Phase.DraggingBase && GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    e.Use();
                    FinishBase();
                    sceneView.Repaint();
                    break;
            }
        }

        private void OnMouseMove(SceneView sceneView, Event e) {
            if (phase == Phase.SettingHeight) {
                UpdateHeight(sceneView, e.mousePosition);
            }
            else if (phase == Phase.Idle) {
                hasHover = ScenePointer.TryGroundPoint(e.mousePosition, PlaneY, out Vector3 point);
                if (hasHover) hoverPoint = SnapToGround(point);
            }

            sceneView.Repaint();
        }

        private void OnMouseDown(SceneView sceneView, Event e, int controlId) {
            if (phase == Phase.Idle) {
                if (!ScenePointer.TryGroundPoint(e.mousePosition, PlaneY, out Vector3 point)) return;

                baseStart = baseEnd = SnapToGround(point);
                lockedPlaneY = SkunkWorksSettings.instance.PlaneHeight;
                phase = Phase.DraggingBase;
                GUIUtility.hotControl = controlId;
                e.Use();
            }
            else if (phase == Phase.SettingHeight) {
                UpdateHeight(sceneView, e.mousePosition);
                Commit();
                e.Use();
            }

            sceneView.Repaint();
        }
        #endregion

        #region Rendering
        public void DrawGizmos(SceneView sceneView) {
            Handles.color = PreviewColor;

            switch (phase) {
                case Phase.Idle:
                    if (hasHover) DrawCursor(hoverPoint);
                    break;

                case Phase.DraggingBase:
                    DrawBase();
                    break;

                case Phase.SettingHeight:
                    DrawBase();
                    Bounds bounds = BuildBounds();
                    Handles.DrawWireCube(bounds.center, bounds.size);
                    Handles.Label(bounds.center + Vector3.up * (bounds.extents.y + 0.2f),
                        $"{GridMath.Format(bounds.size.x)} x {GridMath.Format(bounds.size.y)} x {GridMath.Format(bounds.size.z)}");
                    break;
            }
        }

        private void DrawBase() {
            GetBaseCorners(out Vector3 min, out Vector3 max);
            var corners = new[] {
                new Vector3(min.x, PlaneY, min.z), new Vector3(min.x, PlaneY, max.z),
                new Vector3(max.x, PlaneY, max.z), new Vector3(max.x, PlaneY, min.z)
            };

            Handles.DrawSolidRectangleWithOutline(corners, new Color(PreviewColor.r, PreviewColor.g, PreviewColor.b, 0.15f), PreviewColor);

            if (phase == Phase.DraggingBase) {
                Vector3 center = (min + max) * 0.5f;
                Handles.Label(center, $"{GridMath.Format(max.x - min.x)} x {GridMath.Format(max.z - min.z)}");
            }
        }

        private static void DrawCursor(Vector3 point) {
            float size = HandleUtility.GetHandleSize(point) * 0.12f;
            Handles.DrawLine(point + Vector3.left * size, point + Vector3.right * size);
            Handles.DrawLine(point + Vector3.back * size, point + Vector3.forward * size);
        }
        #endregion

        #region Pending action (Esc / Enter)
        public void Cancel() {
            if (phase == Phase.Idle) return;
            Reset();
            SceneView.RepaintAll();
        }

        public void Confirm() {
            if (phase != Phase.SettingHeight) return;
            Commit();
            SceneView.RepaintAll();
        }
        #endregion

        #region Draft logic
        private void FinishBase() {
            GetBaseCorners(out Vector3 min, out Vector3 max);
            bool valid = max.x - min.x > MinSize && max.z - min.z > MinSize;

            if (!valid) {
                Reset();
                return;
            }

            height = 0f;
            phase = Phase.SettingHeight;
        }

        private void UpdateHeight(SceneView sceneView, Vector2 mousePosition) {
            GetBaseCorners(out Vector3 min, out Vector3 max);
            var anchor = new Vector3((min.x + max.x) * 0.5f, PlaneY, (min.z + max.z) * 0.5f);

            if (ScenePointer.TryHeight(mousePosition, sceneView, anchor, out float worldY)) {
                height = SkunkWorksSettings.instance.SnapValue(worldY - PlaneY);
            }
        }

        private void Commit() {
            SkunkWorksSettings settings = SkunkWorksSettings.instance;
            BrushCommitter.Commit(factory, BuildBounds(), settings.NewBrushOperation, null, null, null,
                settings.NewBrushRole, settings.NewBrushCollides);
            Reset();
        }

        private void Reset() {
            phase = Phase.Idle;
            height = 0f;
            hasHover = false;
            if (GUIUtility.hotControl != 0) GUIUtility.hotControl = 0;
        }

        private void GetBaseCorners(out Vector3 min, out Vector3 max) {
            min = Vector3.Min(baseStart, baseEnd);
            max = Vector3.Max(baseStart, baseEnd);
        }

        /// <summary>A zero height would make a flat brush, so it falls back to one grid cell tall.</summary>
        private Bounds BuildBounds() {
            GetBaseCorners(out Vector3 min, out Vector3 max);
            float effectiveHeight = Mathf.Approximately(height, 0f) ? SkunkWorksSettings.instance.GridSize : height;
            float yA = PlaneY;
            float yB = PlaneY + effectiveHeight;

            var bounds = new Bounds();
            bounds.SetMinMax(
                new Vector3(min.x, Mathf.Min(yA, yB), min.z),
                new Vector3(max.x, Mathf.Max(yA, yB), max.z));
            return bounds;
        }

        private Vector3 SnapToGround(Vector3 point) {
            Vector3 snapped = SkunkWorksSettings.instance.Snap(point);
            snapped.y = PlaneY;
            return snapped;
        }
        #endregion
    }
}
