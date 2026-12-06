using Blackbox.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.SceneSystem {
    public class SceneLoaderEditor : UnityEditor.Editor {
        #region Public API
        public override void OnInspectorGUI() {
            DrawDefaultInspector();

            SceneLoader sceneLoader = (SceneLoader) target;

            if (!EditorApplication.isPlaying) return;

            if (GUILayout.Button("Load (Configured Mode)")) {
                LoadConfigured(sceneLoader);
            }

            if (GUILayout.Button("Load First Scene Group")) {
                LoadSceneGroup(sceneLoader, 0);
            }

            if (GUILayout.Button("Load Test Scene Group")) {
                LoadSceneGroup(sceneLoader, 1);
            }

            if (GUILayout.Button("Load Single Scene")) {
                LoadSingleScene(sceneLoader);
            }
        }
        #endregion
        
        #region Private API
        private static async void LoadConfigured(SceneLoader sceneLoader) {
            await sceneLoader.Load();
        }

        private static async void LoadSceneGroup(SceneLoader sceneLoader, int index) {
            await sceneLoader.LoadSceneGroup(index);
        }

        private static async void LoadSingleScene(SceneLoader sceneLoader) {
            await sceneLoader.LoadSingleScene();
        }
        #endregion
    }
}