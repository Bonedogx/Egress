using Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes {
    /// <summary>
    /// Small borderless popup for entering the text of a note right after choosing
    /// "Add Scene Note/Task/Issue" from the Scene View right-click menu.
    /// </summary>
    internal sealed class SceneNoteQuickAddPopup : EditorWindow {
        private Vector3 _worldPosition;
        private SceneNoteType _noteType;
        private string _text = "";
        private bool _focusSet;

        public static void Show(Vector2 screenPosition, Vector3 worldPosition, SceneNoteType noteType) {
            var window = CreateInstance<SceneNoteQuickAddPopup>();
            window._worldPosition = worldPosition;
            window._noteType = noteType;
            window.ShowAsDropDown(new Rect(screenPosition, Vector2.zero), new Vector2(260, 70));
        }

        private void OnGUI() {
            EditorGUILayout.LabelField($"New {_noteType}", EditorStyles.boldLabel);

            GUI.SetNextControlName("SceneNoteQuickAddField");
            _text = EditorGUILayout.TextField(_text);

            if (!_focusSet) {
                EditorGUI.FocusTextInControl("SceneNoteQuickAddField");
                _focusSet = true;
            }

            bool submit = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return;
            bool cancel = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape;

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if ((GUILayout.Button("Add", GUILayout.Width(60)) || submit) && !string.IsNullOrWhiteSpace(_text)) {
                SceneNotesManager.Instance.AddNote(new SceneNote(_worldPosition, _text, _noteType));
                SceneView.RepaintAll();
                Close();
            }

            EditorGUILayout.EndHorizontal();

            if (cancel) {
                Close();
            }
        }
    }
}
