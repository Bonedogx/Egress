using System.Collections.Generic;
using System.Linq;
using Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data;
using Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Window;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes {
    internal sealed class ToolbarSceneNotes : BaseToolbarElement {
        protected override string Name => "Scene Notes";
        protected override string Tooltip => "View and manage notes, tasks and issues placed in the current scene.";

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var manager = SceneNotesManager.Instance;
            int unresolvedCount = manager.GetCurrentSceneNotes().Count(n => !n.isResolved);
            var icon = EditorGUIUtility.IconContent("d_console.infoicon.sml").image as Texture2D;
            string label = unresolvedCount > 0 ? unresolvedCount.ToString() : "";

            yield return new MainToolbarDropdown(
                new MainToolbarContent(label, icon, Tooltip),
                rect => BuildNotesMenu().DropDown(rect));
        }

        private static GenericMenu BuildNotesMenu() {
            var menu = new GenericMenu();
            var manager = SceneNotesManager.Instance;
            var notes = manager.GetCurrentSceneNotes();

            if (notes.Count == 0) {
                menu.AddDisabledItem(new GUIContent("No notes for this scene"));
            }
            else {
                foreach (SceneNoteType type in new[] { SceneNoteType.Issue, SceneNoteType.Task, SceneNoteType.Note }) {
                    List<SceneNote> notesOfType = notes.Where(n => n.noteType == type).ToList();
                    if (notesOfType.Count == 0) continue;

                    foreach (SceneNote note in notesOfType) {
                        string prefix = note.isResolved ? "✓ " : "";
                        string label = note.text.Length > 60 ? note.text[..60] + "…" : note.text;
                        menu.AddItem(new GUIContent($"{type}/{prefix}{label}"), false, () => GoToNote(note));
                    }
                }
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Add/Note at Scene Center Point"), false, () => QuickAddAtPivot(SceneNoteType.Note));
            menu.AddItem(new GUIContent("Add/Task at Scene Center Point"), false, () => QuickAddAtPivot(SceneNoteType.Task));
            menu.AddItem(new GUIContent("Add/Issue at Scene Center Point"), false, () => QuickAddAtPivot(SceneNoteType.Issue));

            menu.AddSeparator("");

            int resolvedCount = notes.Count(n => n.isResolved);
            if (resolvedCount > 0) {
                menu.AddItem(new GUIContent($"Clear Resolved ({resolvedCount})"), false, ClearResolved);
            }
            else {
                menu.AddDisabledItem(new GUIContent("Clear Resolved"));
            }

            menu.AddItem(new GUIContent("Manage Notes..."), false, SceneNotesWindow.ShowWindow);

            return menu;
        }

        private static void GoToNote(SceneNote note) {
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null) return;

            sceneView.pivot = note.position;
            sceneView.Repaint();
        }

        private static void QuickAddAtPivot(SceneNoteType noteType) {
            var sceneView = SceneView.lastActiveSceneView;
            Vector3 worldPosition = sceneView != null ? sceneView.pivot : Vector3.zero;
            Vector2 screenPosition = sceneView != null ? sceneView.position.center : Vector2.zero;

            SceneNoteQuickAddPopup.Show(screenPosition, worldPosition, noteType);
        }

        private static void ClearResolved() {
            var manager = SceneNotesManager.Instance;
            List<SceneNote> resolved = manager.GetCurrentSceneNotes().Where(n => n.isResolved).ToList();

            foreach (SceneNote note in resolved) {
                manager.RemoveNote(note);
            }
        }
    }
}
