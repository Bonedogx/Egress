using System.Collections.Generic;
using Blackbox.Core.Logger;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Editor.Bootstrapper {
    [InitializeOnLoad]
    public class SceneBootstrapper {
        #region Private Fields

        private static bool _shouldLogsInConsole = true;
        private const string KShouldLoadBootstrap = "LoadBootstrapScene";

        private const string KLoadBootstrapMenu = "Bootstrapper/Load Bootstrap Scene On Play";
        private const string KDontLoadBootstrapMenu = "Bootstrapper/Don't Load Bootstrap Scene On Play";

        // Tracks every scene path this class opened, so unload only closes what it's
        // responsible for - works uniformly for SingleScene or SceneGroup mode.
        private static readonly List<string> loadedByUsPaths = new();

        private static string BootstrapScenePath => SceneBootstrapSettings.Instance.BootstrapScene?.GetScenePath();

        private static bool ShouldLoadBootstrapScene {
            get => EditorPrefs.GetBool(KShouldLoadBootstrap, true);
            set => EditorPrefs.SetBool(KShouldLoadBootstrap, value);
        }

        #endregion

        #region Static Mode State Changed

        static SceneBootstrapper() {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange playModeStateChange) {
            CustomLogger.Log(_shouldLogsInConsole, $"[SceneBootstrapper] PlayModeStateChange: {playModeStateChange} " +
                                                   $"(ShouldLoadBootstrapScene = {ShouldLoadBootstrapScene})");

            if (!ShouldLoadBootstrapScene) {
                CustomLogger.Log(_shouldLogsInConsole, "[SceneBootstrapper] Disabled via menu toggle - skipping.");
                return;
            }

            switch (playModeStateChange) {
                case PlayModeStateChange.ExitingEditMode:
                    TryLoadBootstrapContentAdditively();
                    break;

                case PlayModeStateChange.EnteredEditMode:
                    TryUnloadBootstrapContent();
                    break;
            }
        }

        #endregion

        #region Private API

        private static void TryLoadBootstrapContentAdditively() {
            SceneBootstrapSettings settings = SceneBootstrapSettings.Instance;

            if (settings.LoadMode == BootstrapLoadMode.SceneGroup) {
                TryLoadBootstrapGroupAdditively(settings);
            }
            else {
                TryLoadBootstrapSceneAdditively();
            }
        }

        private static void TryLoadBootstrapGroupAdditively(SceneBootstrapSettings settings) {
            var group = settings.BootstrapSceneGroup;
            if (group == null || group.Scenes == null || group.Scenes.Count == 0) {
                CustomLogger.LogWarning(_shouldLogsInConsole,
                    "[SceneBootstrapper] LoadMode is SceneGroup but no BootstrapSceneGroup (or it has no scenes) is assigned - nothing will be loaded.");
                return;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();

            foreach (var sceneData in group.Scenes) {
                string path = sceneData.Reference?.GetScenePath();
                if (string.IsNullOrEmpty(path)) {
                    CustomLogger.LogWarning(_shouldLogsInConsole,
                        $"[SceneBootstrapper] Skipping scene group entry '{sceneData.Reference?.SceneName}' - no valid scene path.");
                    continue;
                }

                if (IsSceneOpen(path)) {
                    CustomLogger.Log(_shouldLogsInConsole,
                        $"[SceneBootstrapper] '{path}' is already open - not loading a duplicate.");
                    continue;
                }

                LoadScenePath(path);
            }

            EditorSceneManager.SetActiveScene(activeScene);
            CustomLogger.Log(_shouldLogsInConsole,
                $"[SceneBootstrapper] Bootstrap scene group loaded ({loadedByUsPaths.Count} scene(s) opened by us).");
        }

        private static void TryLoadBootstrapSceneAdditively() {
            string bootstrapPath = BootstrapScenePath;
            CustomLogger.Log(_shouldLogsInConsole,
                $"[SceneBootstrapper] ExitingEditMode. Resolved bootstrap scene path: '{bootstrapPath}'");

            if (string.IsNullOrEmpty(bootstrapPath)) {
                CustomLogger.LogWarning(_shouldLogsInConsole,
                    "[SceneBootstrapper] No bootstrap scene assigned in SceneBootstrapSettings " +
                    "(Bootstrapper/Select Settings Asset) - nothing will be loaded.");
                return;
            }

            if (IsSceneOpen(bootstrapPath)) {
                CustomLogger.Log(_shouldLogsInConsole,
                    "[SceneBootstrapper] Bootstrap scene is already open - not loading a duplicate.");
                return;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();
            CustomLogger.Log(_shouldLogsInConsole,
                $"[SceneBootstrapper] Active scene before load: '{activeScene.path}'. Scene count before load: {SceneManager.sceneCount}. Opening bootstrap scene additively...");

            if (!LoadScenePath(bootstrapPath)) return;

            EditorSceneManager.SetActiveScene(activeScene);
            CustomLogger.Log(_shouldLogsInConsole,
                $"[SceneBootstrapper] Bootstrap scene loaded additively. Scene count after load: {SceneManager.sceneCount}. Active scene restored to: {activeScene.path}");
        }

        // Opens a single scene path additively and records it for later cleanup. Returns false on failure.
        private static bool LoadScenePath(string path) {
            Scene loadedScene;
            try {
                loadedScene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            catch (System.Exception e) {
                CustomLogger.LogError(_shouldLogsInConsole,
                    $"[SceneBootstrapper] EditorSceneManager.OpenScene threw for '{path}': {e}");
                return false;
            }

            if (!loadedScene.IsValid()) {
                CustomLogger.LogError(_shouldLogsInConsole,
                    $"[SceneBootstrapper] OpenScene returned an INVALID scene for path '{path}'. " +
                    "Check the path is correct and the scene file still exists at that location.");
                return false;
            }

            loadedByUsPaths.Add(path);
            return true;
        }

        private static void TryUnloadBootstrapContent() {
            if (loadedByUsPaths.Count == 0) {
                CustomLogger.Log(_shouldLogsInConsole,
                    "[SceneBootstrapper] EnteredEditMode. No bootstrap content was loaded by us - nothing to unload.");
                return;
            }

            foreach (string path in loadedByUsPaths) {
                UnloadScenePath(path);
            }

            loadedByUsPaths.Clear();
        }

        private static void UnloadScenePath(string path) {
            if (string.IsNullOrEmpty(path))
                return;

            Scene scene = SceneManager.GetSceneByPath(path);

            // Runtime scene transitions may already have unloaded it.
            if (!scene.IsValid() || !scene.isLoaded) {
                CustomLogger.Log(
                    _shouldLogsInConsole,
                    $"[SceneBootstrapper] '{path}' was already unloaded during Play Mode."
                );

                return;
            }

            EditorSceneManager.CloseScene(scene, true);

            CustomLogger.Log(
                _shouldLogsInConsole,
                $"[SceneBootstrapper] Unloaded '{path}' on return to Edit mode."
            );
        }

        private static bool IsSceneOpen(string scenePath) {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                if (SceneManager.GetSceneAt(i).path == scenePath) {
                    return true;
                }
            }

            return false;
        }

        [MenuItem(KLoadBootstrapMenu)] private static void EnableBootstrapper() => ShouldLoadBootstrapScene = true;

        [MenuItem(KLoadBootstrapMenu, true)]
        private static bool ValidateEnableBootstrapper() => !ShouldLoadBootstrapScene;

        [MenuItem(KDontLoadBootstrapMenu)]
        private static void DisableBootstrapper() => ShouldLoadBootstrapScene = false;

        [MenuItem(KDontLoadBootstrapMenu, true)]
        private static bool ValidateDisableBootstrapper() => ShouldLoadBootstrapScene;

        // ── Debug Menu ──────────────────────────────────────────────────

        [MenuItem("Bootstrapper/Debug/Log Resolved Bootstrap Scene Path")]
        private static void LogResolvedPath() {
            CustomLogger.Log(_shouldLogsInConsole,
                $"[SceneBootstrapper] BootstrapScenePath resolves to: '{BootstrapScenePath}'");
        }

        [MenuItem("Bootstrapper/Debug/Log SceneBootstrapSettings Status")]
        private static void LogSettingsStatus() {
            SceneBootstrapSettings settings = SceneBootstrapSettings.Instance;
            string assetPath = AssetDatabase.GetAssetPath(settings);
            string sceneName = settings.BootstrapScene?.SceneName;
            string scenePath = settings.BootstrapScene?.GetScenePath();

            CustomLogger.Log(_shouldLogsInConsole,
                $"[SceneBootstrapper] Settings asset path: '{assetPath}'\n" +
                $"LoadMode: {settings.LoadMode}\n" +
                $"BootstrapScene assigned: {settings.BootstrapScene != null}\n" +
                $"SceneName: '{sceneName}'\n" +
                $"ScenePath: '{scenePath}'\n" +
                $"BootstrapSceneGroup assigned: {settings.BootstrapSceneGroup != null}\n" +
                $"ShouldLoadBootstrapScene: {ShouldLoadBootstrapScene}\n" +
                $"Currently loaded-by-us paths: {loadedByUsPaths.Count}");
        }

        [MenuItem("Bootstrapper/Debug/Log Currently Loaded Scenes")]
        private static void LogLoadedScenes() {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"[SceneBootstrapper] {SceneManager.sceneCount} scene(s) currently loaded:");

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene s = SceneManager.GetSceneAt(i);
                bool isActive = s == SceneManager.GetActiveScene();
                sb.AppendLine(
                    $"  [{i}] '{s.name}' path='{s.path}' isLoaded={s.isLoaded} rootCount={s.rootCount}{(isActive ? "  <-- ACTIVE" : "")}");
            }

            CustomLogger.Log(_shouldLogsInConsole, sb.ToString());
        }

        [MenuItem("Bootstrapper/Debug/Ping Bootstrap Scene Asset")]
        private static void PingBootstrapSceneAsset() {
            string path = BootstrapScenePath;

            if (string.IsNullOrEmpty(path)) {
                CustomLogger.LogWarning(_shouldLogsInConsole,
                    "[SceneBootstrapper] Cannot ping - BootstrapScenePath is empty.");
                return;
            }

            Object sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (sceneAsset == null) {
                CustomLogger.LogError(_shouldLogsInConsole,
                    $"[SceneBootstrapper] No SceneAsset found at path '{path}'. It may have been moved/deleted.");
                return;
            }

            Selection.activeObject = sceneAsset;
            EditorGUIUtility.PingObject(sceneAsset);
            CustomLogger.Log(_shouldLogsInConsole, $"[SceneBootstrapper] Pinged bootstrap scene asset at '{path}'.");
        }

        [MenuItem("Bootstrapper/Debug/Force Load Bootstrap Scene Now")]
        private static void ForceLoadBootstrapSceneNow() {
            CustomLogger.Log(_shouldLogsInConsole,
                "[SceneBootstrapper] Manual force-load triggered (outside Play mode transition).");
            TryLoadBootstrapContentAdditively();
        }

        [MenuItem("Bootstrapper/Debug/Force Load Bootstrap Scene Now", true)]
        private static bool ValidateForceLoadBootstrapSceneNow() => !EditorApplication.isPlaying;

        [MenuItem("Bootstrapper/Debug/Force Unload Bootstrap Scene Now")]
        private static void ForceUnloadBootstrapSceneNow() {
            if (loadedByUsPaths.Count == 0) {
                CustomLogger.LogWarning(_shouldLogsInConsole,
                    "[SceneBootstrapper] No bootstrap content is currently tracked as loaded by us.");
                return;
            }

            if (SceneManager.sceneCount <= loadedByUsPaths.Count) {
                CustomLogger.LogWarning(_shouldLogsInConsole,
                    "[SceneBootstrapper] Refusing to unload - it would close every open scene.");
                return;
            }

            TryUnloadBootstrapContent();
            CustomLogger.Log(_shouldLogsInConsole, "[SceneBootstrapper] Manually force-unloaded bootstrap content.");
        }

        [MenuItem("Bootstrapper/Debug/Toggle Verbose Logging")]
        private static void ToggleVerboseLogging() {
            _shouldLogsInConsole = !_shouldLogsInConsole;
            Debug.Log($"[SceneBootstrapper] Verbose logging is now {(_shouldLogsInConsole ? "ON" : "OFF")}.");
        }

        #endregion
    }
}