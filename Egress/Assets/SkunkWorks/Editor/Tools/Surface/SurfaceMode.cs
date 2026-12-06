using SkunkWorks.Core;
using SkunkWorks.UI;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools.Surface {
    /// <summary>
    /// Hammer's face-edit tool. Click a brush face to select it (Ctrl/Cmd+click adds or removes faces), then edit its UVs
    /// and material in the Surface panel. Shift+click pastes copied surface settings onto the clicked face. Esc deselects.
    /// </summary>
    public sealed class SurfaceMode : IToolMode, ISceneInputHandler, ISceneGizmoRenderer, IInteractiveMode {
        public const string ModeId = "skunkworks.surface";

        private static readonly Color SelectedColor = new(0.85f, 0.54f, 0.17f, 1f);
        private static readonly Color HoverColor = new(1f, 1f, 1f, 1f);

        private FacePick hover;
        private bool hasHover;

        public string Id => ModeId;
        public string DisplayName => "Surface";
        public string Tooltip => "Click a face to edit its UVs and material. Ctrl/Cmd+click adds faces, Shift+click pastes copied settings.";
        public int Order => 40;

        public bool HasPendingAction => SurfaceSelection.Count > 0;

        public void OnEnter() {
            hasHover = false;
            if (!EditorWindow.HasOpenInstances<SurfaceWindow>()) EditorWindow.GetWindow<SurfaceWindow>("Surface", false);
        }

        public void OnExit() {
            hasHover = false;
            SurfaceSelection.Clear();
        }

        #region Input
        public void HandleInput(SceneView sceneView, Event e) {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            sceneView.wantsMouseMove = true;

            switch (e.type) {
                case EventType.Layout:
                    UnityEditor.HandleUtility.AddDefaultControl(controlId);
                    break;

                case EventType.MouseMove:
                    hasHover = FacePicker.TryPick(UnityEditor.HandleUtility.GUIPointToWorldRay(e.mousePosition), out hover);
                    sceneView.Repaint();
                    break;

                case EventType.MouseDown when e.button == 0 && !e.alt:
                    OnMouseDown(e);
                    sceneView.Repaint();
                    break;
            }
        }

        private static void OnMouseDown(Event e) {
            bool additive = EditorGUI.actionKey;

            if (!FacePicker.TryPick(UnityEditor.HandleUtility.GUIPointToWorldRay(e.mousePosition), out FacePick pick)) {
                if (!additive && !e.shift) SurfaceSelection.Clear();
                e.Use();
                return;
            }

            if (e.shift && SurfaceEditor.HasCopy) SurfaceEditor.PasteToFace(pick);
            else if (additive) SurfaceSelection.Toggle(pick);
            else SurfaceSelection.SelectOnly(pick);

            e.Use();
        }
        #endregion

        #region Rendering
        public void DrawGizmos(SceneView sceneView) {
            foreach (SurfaceSelection.Entry entry in SurfaceSelection.Entries) {
                DrawFace(entry.Mesh, entry.Face, SelectedColor, 0.3f);
            }

            if (hasHover && hover.Mesh != null) DrawFace(hover.Mesh, hover.Face, HoverColor, 0.1f);
        }

        private static void DrawFace(UnityEngine.ProBuilder.ProBuilderMesh mesh, UnityEngine.ProBuilder.Face face, Color color, float fillAlpha) {
            Transform t = mesh.transform;
            var positions = mesh.positions;
            var indexes = face.indexes;

            Color previous = Handles.color;
            Handles.color = new Color(color.r, color.g, color.b, fillAlpha);
            for (int i = 0; i + 2 < indexes.Count; i += 3) {
                Handles.DrawAAConvexPolygon(
                    t.TransformPoint(positions[indexes[i]]),
                    t.TransformPoint(positions[indexes[i + 1]]),
                    t.TransformPoint(positions[indexes[i + 2]]));
            }

            Handles.color = color;
            foreach (UnityEngine.ProBuilder.Edge edge in face.edges) {
                Handles.DrawLine(t.TransformPoint(positions[edge.a]), t.TransformPoint(positions[edge.b]));
            }

            Handles.color = previous;
        }
        #endregion

        #region Pending action (Esc)
        public void Cancel() => SurfaceSelection.Clear();
        public void Confirm() { }
        #endregion
    }
}