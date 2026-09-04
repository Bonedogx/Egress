using Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data;
using UnityEditor;
using UnityEditor.Actions;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes {
    /// <summary>
    /// Lets the user move the mouse to aim a preview marker in the Scene View, click to confirm
    /// the position, then opens the quick-add popup there. Started from the Scene view's native
    /// right-click context menu (Unity 6+ EditorAction / CONTEXT menu item system). Press Esc to
    /// cancel at any point.
    /// </summary>
    internal abstract class PlaceSceneNoteActionBase : EditorAction {
        protected abstract SceneNoteType NoteType { get; }

        bool _hasValidPosition;
        Vector3 _previewPosition;
        Vector2 _confirmScreenPosition;

        public override void OnSceneGUI(SceneView sceneView) {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddControl(id, 0f);

            if (e.type == EventType.MouseMove) {
                _hasValidPosition = HandleUtility.PlaceObject(e.mousePosition, out _previewPosition, out _);
                sceneView.Repaint();
            }

            if (e.type == EventType.Repaint && _hasValidPosition) {
                Handles.color = Color.white;
                float size = HandleUtility.GetHandleSize(_previewPosition) * 0.1f;
                Handles.SphereHandleCap(0, _previewPosition, Quaternion.identity, size, EventType.Repaint);
            }

            // No modifiers so orbiting/panning the camera (which uses Alt/right-drag) still works.
            if (e.type == EventType.MouseDown && e.button == 0 && e.modifiers == EventModifiers.None) {
                GUIUtility.hotControl = id;
                e.Use();
            }

            if (GUIUtility.hotControl == id && e.type == EventType.MouseUp) {
                e.Use();
                GUIUtility.hotControl = 0;
                _confirmScreenPosition = GUIUtility.GUIToScreenPoint(e.mousePosition);
                Finish(_hasValidPosition ? EditorActionResult.Success : EditorActionResult.Canceled);
            }

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) {
                Finish(EditorActionResult.Canceled);
            }
        }

        protected override void OnFinish(EditorActionResult result) {
            if (result != EditorActionResult.Success) return;

            SceneNoteQuickAddPopup.Show(_confirmScreenPosition, _previewPosition, NoteType);
        }
    }

    internal sealed class PlaceSceneNoteAction : PlaceSceneNoteActionBase {
        protected override SceneNoteType NoteType => SceneNoteType.Note;

        [MenuItem("CONTEXT/GameObjectToolContext/Add Scene Note")]
        static void Init() => Start<PlaceSceneNoteAction>();
    }

    internal sealed class PlaceSceneTaskAction : PlaceSceneNoteActionBase {
        protected override SceneNoteType NoteType => SceneNoteType.Task;

        [MenuItem("CONTEXT/GameObjectToolContext/Add Scene Task")]
        static void Init() => Start<PlaceSceneTaskAction>();
    }

    internal sealed class PlaceSceneIssueAction : PlaceSceneNoteActionBase {
        protected override SceneNoteType NoteType => SceneNoteType.Issue;

        [MenuItem("CONTEXT/GameObjectToolContext/Add Scene Issue")]
        static void Init() => Start<PlaceSceneIssueAction>();
    }
}
