using System.Linq;
using Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Window {
    public sealed class SceneNotesWindow : EditorWindow {
        private SceneNotesManager _manager;
        private Vector2 _scrollPosition;
        private string _newNoteText = "";
        private SceneNoteType _newNoteType = SceneNoteType.Note;
        private bool _showResolved = true;

        private GUIStyle _headerBackgroundStyle;
        private GUIStyle _cardStyle;
        private bool _stylesInitialized;

        public static void ShowWindow() {
            var window = GetWindow<SceneNotesWindow>("Scene Notes");
            window.minSize = new Vector2(420, 350);
            window.Show();
        }

        private void OnEnable() {
            _manager = SceneNotesManager.Instance;
        }

        private void InitializeStyles() {
            Texture2D headerBgTex = MakeTex(new Color(0.15f, 0.15f, 0.15f));
            Texture2D cardBgTex = MakeTex(new Color(0.22f, 0.22f, 0.22f));

            _headerBackgroundStyle = new GUIStyle { normal = { background = headerBgTex }, padding = new RectOffset(10, 10, 7, 7) };
            _cardStyle = new GUIStyle(GUI.skin.box) {
                padding = new RectOffset(10, 10, 8, 8), margin = new RectOffset(0, 0, 5, 0),
                normal = { background = cardBgTex }
            };

            _stylesInitialized = true;
        }

        private void OnGUI() {
            if (!_stylesInitialized) InitializeStyles();

            DrawHeader();
            DrawFilterBar();
            DrawNotesList();
        }

        private void DrawHeader() {
            EditorGUILayout.BeginVertical(_headerBackgroundStyle);

            _newNoteText = EditorGUILayout.TextField("Note", _newNoteText);

            EditorGUILayout.BeginHorizontal();
            _newNoteType = (SceneNoteType) EditorGUILayout.EnumPopup(_newNoteType, GUILayout.Width(80));

            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_newNoteText))) {
                if (GUILayout.Button("Add at Scene Pivot")) {
                    AddNoteAtScenePivot();
                }

                using (new EditorGUI.DisabledScope(Selection.activeTransform == null)) {
                    if (GUILayout.Button("Add at Selection")) {
                        AddNote(Selection.activeTransform.position);
                    }
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawFilterBar() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            _showResolved = EditorGUILayout.ToggleLeft("Show Resolved", _showResolved, GUILayout.Width(110));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawNotesList() {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            var notes = _manager.GetCurrentSceneNotes()
                .Where(n => _showResolved || !n.isResolved)
                .ToList();

            if (notes.Count == 0) {
                EditorGUILayout.HelpBox("No notes for this scene yet.", MessageType.Info);
            }
            else {
                foreach (SceneNote note in notes) {
                    EditorGUILayout.BeginVertical(_cardStyle);
                    DrawNoteCard(note);
                    EditorGUILayout.EndVertical();
                    EditorGUILayout.Space(4);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawNoteCard(SceneNote note) {
            EditorGUILayout.BeginHorizontal();

            bool newResolved = EditorGUILayout.ToggleLeft($"[{note.noteType}]", note.isResolved, GUILayout.Width(90));
            if (newResolved != note.isResolved) {
                _manager.ToggleResolved(note);
            }

            EditorGUI.BeginChangeCheck();
            string newText = EditorGUILayout.TextField(note.text);
            if (EditorGUI.EndChangeCheck()) {
                note.text = newText;
                _manager.Save();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{note.author} • {note.createdDate}", EditorStyles.miniLabel);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Go To", EditorStyles.miniButton, GUILayout.Width(60))) {
                FrameNote(note);
            }

            if (GUILayout.Button("Delete", EditorStyles.miniButton, GUILayout.Width(60)) &&
                EditorUtility.DisplayDialog("Delete Note", "Delete this note?", "Yes", "No")) {
                _manager.RemoveNote(note);
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void AddNoteAtScenePivot() {
            var sceneView = SceneView.lastActiveSceneView;
            Vector3 position = sceneView != null ? sceneView.pivot : Vector3.zero;
            AddNote(position);
        }

        private void AddNote(Vector3 position) {
            var note = new SceneNote(position, _newNoteText, _newNoteType);
            _manager.AddNote(note);
            _newNoteText = "";
            GUI.FocusControl(null);
            SceneView.RepaintAll();
        }

        private static void FrameNote(SceneNote note) {
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null) return;

            sceneView.pivot = note.position;
            sceneView.Repaint();
        }

        private static Texture2D MakeTex(Color color) {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
