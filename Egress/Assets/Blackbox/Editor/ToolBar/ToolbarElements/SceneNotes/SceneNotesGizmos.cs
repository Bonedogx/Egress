using Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes {
    /// <summary>
    /// Draws a colored marker and label in the Scene View for every <see cref="SceneNote"/>
    /// belonging to the active scene. Resolved notes are drawn at reduced opacity.
    /// </summary>
    [InitializeOnLoad]
    internal static class SceneNotesGizmos {
        private static readonly Color noteColor = new(1f, 0.85f, 0.1f, 1f);
        private static readonly Color taskColor = new(0f, 0f, 1f, 1f);
        private static readonly Color issueColor = new(1f, 0f, 0f, 1f);

        static SceneNotesGizmos() {
            SceneView.duringSceneGui -= OnSceneGui;
            SceneView.duringSceneGui += OnSceneGui;
        }

        private static void OnSceneGui(SceneView sceneView) {
            var notes = SceneNotesManager.Instance.GetCurrentSceneNotes();

            for (int i = 0; i < notes.Count; i++) {
                DrawNote(notes[i]);
            }
        }

        private static void DrawNote(SceneNote note) {
            Color color = ColorFor(note.noteType);
            if (note.isResolved) color.a = 0.35f;

            Handles.color = color;
            float size = HandleUtility.GetHandleSize(note.position) * 0.15f;
            Handles.SphereHandleCap(0, note.position, Quaternion.identity, size, EventType.Repaint);

            string prefix = note.isResolved ? "[Done] " : $"[{note.noteType}] ";
            var style = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = color } };
            Handles.Label(note.position + Vector3.up * (size * 2f), prefix + note.text, style);
        }

        private static Color ColorFor(SceneNoteType type) {
            return type switch {
                SceneNoteType.Task => taskColor,
                SceneNoteType.Issue => issueColor,
                _ => noteColor
            };
        }
    }
}
