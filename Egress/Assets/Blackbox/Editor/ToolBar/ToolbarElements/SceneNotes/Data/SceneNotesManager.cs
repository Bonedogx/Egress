using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data {
    /// <summary>
    /// Persists and provides access to <see cref="SceneNote"/> data on a per-scene basis.
    /// Follows the same singleton asset pattern as SceneBookmarksManager / FavoritesManager.
    /// </summary>
    public sealed class SceneNotesManager : ScriptableObject {
        private const string AssetPath = "Assets/Settings/CustomToolbar/SceneNotes.asset";

        [SerializeField] private List<SceneNoteData> allScenesData = new();

        private static SceneNotesManager instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() {
            instance = null;
        }

        public static SceneNotesManager Instance {
            get {
                if (instance == null) {
                    instance = AssetDatabase.LoadAssetAtPath<SceneNotesManager>(AssetPath);

                    if (instance == null) {
                        instance = CreateInstance<SceneNotesManager>();
                        Directory.CreateDirectory(Path.GetDirectoryName(AssetPath)!);
                        AssetDatabase.CreateAsset(instance, AssetPath);
                        AssetDatabase.SaveAssets();
                    }
                }

                return instance;
            }
        }

        private SceneNoteData GetCurrentSceneData() {
            string currentSceneGuid = GetCurrentSceneGuid();

            if (string.IsNullOrEmpty(currentSceneGuid)) {
                return null;
            }

            SceneNoteData sceneData = allScenesData.Find(data => data.sceneGuid == currentSceneGuid);

            if (sceneData == null) {
                sceneData = new SceneNoteData(currentSceneGuid);
                allScenesData.Add(sceneData);
            }

            return sceneData;
        }

        /// <summary>Returns all notes belonging to the currently active scene.</summary>
        public List<SceneNote> GetCurrentSceneNotes() {
            SceneNoteData sceneData = GetCurrentSceneData();

            return sceneData?.notes ?? new List<SceneNote>();
        }

        /// <summary>Adds a note to the currently active scene and saves.</summary>
        public void AddNote(SceneNote note) {
            SceneNoteData sceneData = GetCurrentSceneData();

            if (sceneData != null) {
                sceneData.notes.Add(note);
                Save();
            }
        }

        /// <summary>Removes a note from the currently active scene and saves.</summary>
        public void RemoveNote(SceneNote note) {
            SceneNoteData sceneData = GetCurrentSceneData();

            if (sceneData != null) {
                sceneData.notes.Remove(note);
                Save();
            }
        }

        /// <summary>Flips a note's resolved state and saves.</summary>
        public void ToggleResolved(SceneNote note) {
            note.isResolved = !note.isResolved;
            Save();
        }

        private static string GetCurrentSceneGuid() {
            Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            if (!activeScene.IsValid()) {
                return null;
            }

            string scenePath = activeScene.path;

            if (string.IsNullOrEmpty(scenePath)) {
                return null;
            }

            return AssetDatabase.AssetPathToGUID(scenePath);
        }

        public void Save() {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }
    }
}
