using SkunkWorks.Core;
using SkunkWorks.Grid;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace SkunkWorks.Tools {
    /// <summary>
    /// The Scene view tool. Stays thin: draws the grid and HUD, then hands events to whichever IToolMode is
    /// selected. Modes claim mouse input themselves (HandleUtility.AddDefaultControl) so selection still works until they do.
    /// </summary>
    [EditorTool("SkunkWorks")]
    public sealed class SkunkWorksTool : EditorTool {
        private static GUIContent cachedIcon;

        public static bool IsActive => ToolManager.activeToolType == typeof(SkunkWorksTool);

        public override GUIContent toolbarIcon => cachedIcon ??= new GUIContent(
            EditorGUIUtility.IconContent("d_Grid.BoxTool").image,
            "SkunkWorks: Hammer-style brush editing on top of ProBuilder.");

        public override void OnActivated() {
            SkunkWorksSettings.Changed -= RepaintScene;
            SkunkWorksSettings.Changed += RepaintScene;
            SkunkWorksSession.BeginSession();
        }

        public override void OnWillBeDeactivated() {
            SkunkWorksSettings.Changed -= RepaintScene;
            SkunkWorksSession.EndSession();
        }

        public override void OnToolGUI(EditorWindow window) {
            if (window is not SceneView sceneView) return;

            SkunkWorksSession.BeginSession(); // Idempotent; covers re-activation after a domain reload.
            sceneView.wantsMouseMove = true;

            IToolMode mode = SkunkWorksSession.ActiveMode;
            Event e = Event.current;
            SkunkWorksSettings settings = SkunkWorksSettings.instance;

            PlanePicker.TrackMouse(e);
            PlanePicker.ProcessRequest(e);
            (mode as ISceneHandlesDrawer)?.DoHandles(sceneView);

            if (e.type == EventType.Repaint) {
                GridRenderer.Draw(sceneView, settings.GridSize, settings.PlaneHeight);
                (mode as ISceneGizmoRenderer)?.DrawGizmos(sceneView);
                DrawHud(mode, settings);
                return;
            }

            (mode as ISceneInputHandler)?.HandleInput(sceneView, e);
        }

        private static void DrawHud(IToolMode mode, SkunkWorksSettings settings) {
            string snap = settings.SnapEnabled ? string.Empty : "  (snap off)";
            Handles.BeginGUI();
            GUI.Label(new Rect(12f, 30f, 480f, 20f),
                $"SkunkWorks - {mode?.DisplayName ?? "No mode"} - Grid {GridMath.Format(settings.GridSize)} - Plane Y {GridMath.Format(settings.PlaneHeight)}{snap}",
                EditorStyles.boldLabel);
            Handles.EndGUI();
        }

        private static void RepaintScene() => SceneView.RepaintAll();
    }
}
