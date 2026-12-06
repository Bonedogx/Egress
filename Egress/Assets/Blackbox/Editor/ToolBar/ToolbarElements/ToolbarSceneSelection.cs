using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarSceneSelection : BaseToolbarElement {
        private readonly List<string> _scenePaths = new();
        private Dictionary<string, int> _buildSceneData = new();
        private string _activeSceneName = "";
        private bool _scenesDirty = true;

        protected override string Name => "Scene Selection";
        protected override string Tooltip => "Select a scene from the 'Assets/' folder.";

        public override void OnInit() {
            EditorSceneManager.sceneOpened -= OnSceneChanged;
            EditorSceneManager.sceneOpened += OnSceneChanged;
            EditorBuildSettings.sceneListChanged -= OnSceneListChanged;
            EditorBuildSettings.sceneListChanged += OnSceneListChanged;
            EditorApplication.projectChanged -= OnSceneListChanged;
            EditorApplication.projectChanged += OnSceneListChanged;

            _activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        }

        private void OnSceneChanged(Scene scene, OpenSceneMode mode) {
            _activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            RequestRefresh();
        }

        // Cheap on purpose: this fires on every asset change, so it only flags the list
        // as stale. The expensive rebuild happens when the dropdown is opened.
        private void OnSceneListChanged() {
            _scenesDirty = true;

            string name = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (name != _activeSceneName) {
                _activeSceneName = name;
                RequestRefresh();
            }
        }

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_SceneAsset Icon").image as Texture2D;
            yield return new MainToolbarDropdown(
                new MainToolbarContent(_activeSceneName, icon, Tooltip),
                rect => BuildSceneMenu().DropDown(rect)) { enabled = !EditorApplication.isPlaying };
        }

        private GenericMenu BuildSceneMenu() {
            if (_scenesDirty) {
                RefreshScenesList();
                _scenesDirty = false;
            }

            var menu = new GenericMenu();

            if (_scenePaths.Count == 0) {
                menu.AddDisabledItem(new GUIContent("No scenes found in project"));
                return menu;
            }

            var ignoredScenes = new List<string> { "Basic", "Standard" };
            var buildScenes = new List<(string path, int buildIndex)>();
            var otherScenes = new List<string>();

            foreach (string path in _scenePaths) {
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (ignoredScenes.Contains(sceneName)) continue;

                if (_buildSceneData.TryGetValue(path, out int buildIndex))
                    buildScenes.Add((path, buildIndex));
                else
                    otherScenes.Add(path);
            }

            buildScenes.Sort(static (a, b) => a.buildIndex.CompareTo(b.buildIndex));

            foreach ((string path, int buildIndex) in buildScenes) {
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
                menu.AddItem(new GUIContent($"{sceneName}   [{buildIndex}]"), false, () => OpenScene(path));
            }

            if (buildScenes.Count > 0 && otherScenes.Count > 0) menu.AddSeparator("");

            foreach (string path in otherScenes) {
                string menuPath = path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                    ? path["Assets/".Length..]
                    : path;
                menuPath = menuPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                    ? menuPath[..^".unity".Length]
                    : menuPath;
                menu.AddItem(new GUIContent(menuPath), false, () => OpenScene(path));
            }

            return menu;
        }

        private void RefreshScenesList() {
            _scenePaths.Clear();
            _buildSceneData = new Dictionary<string, int>();

            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++) {
                if (!string.IsNullOrEmpty(EditorBuildSettings.scenes[i].path))
                    _buildSceneData[EditorBuildSettings.scenes[i].path] = i;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:scene", new[] { "Assets" })) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                    _scenePaths.Add(path);
            }

            _scenePaths.Sort(static (a, b) => {
                int dA = a.Count(static c => c == '/');
                int dB = b.Count(static c => c == '/');
                return dA != dB ? dA.CompareTo(dB) : string.Compare(a, b, StringComparison.Ordinal);
            });
        }

        private static void OpenScene(string path) {
            if (EditorApplication.isPlaying ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path);
        }
    }
}