using System.Collections.Generic;
using Blackbox.Logger;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Bootstrapper {
    [InitializeOnLoad]
    public class SceneBootstrapper {
        #region Private Fields
        private static bool shouldLogsInConsole = true;
        private const string k_ShouldLoadBootstrap = "LoadBootstrapScene";

        private const string k_LoadBootstrapMenu = "Bootstrapper/Load Bootstrap Scene On Play";
        private const string k_DontLoadBootstrapMenu = "Bootstrapper/Don't Load Bootstrap Scene On Play";

        // Tracks every scene path this class opened, so unload only closes what it's
        // responsible for - works uniformly for SingleScene or SceneGroup mode.
        private static readonly List<string> loadedByUsPaths = new();

        private static string BootstrapScenePath => SceneBootstrapSettings.Instance.BootstrapScene?.GetScenePath();

        private static bool ShouldLoadBootstrapScene {
            get => EditorPrefs.GetBool(k_ShouldLoadBootstrap, true);
            set => EditorPrefs.SetBool(k_ShouldLoadBootstrap, value);
        }
        #endregion
        
        static SceneBootstrapper() {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange playModeStateChange) {
            CustomLogger.Log(shouldLogsInConsole, $"[SceneBootstrapper] PlayModeStateChange: {playModeStateChange} " +
                                                   $"(ShouldLoadBootstrapScene = {ShouldLoadBootstrapScene})");

            if (!ShouldLoadBootstrapScene) {
                CustomLogger.Log(shouldLogsInConsole, "[SceneBootstrapper] Disabled via menu toggle - skipping.");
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

        private static void TryLoadBootstrapContentAdditively() {
            SceneBootstrapSettings settings = SceneBootstrapSettings.Instance;

            if (settings.LoadMode == BootstrapLoadMode.SceneGroup) {
                TryLoadBootstrapGroupAdditively(settings);
            } else {
                TryLoadBootstrapSceneAdditively();
            }
        }

        private static void TryLoadBootstrapGroupAdditively(SceneBootstrapSettings settings) {
            var group = settings.BootstrapSceneGroup;
            if (group == null || group.Scenes == null || group.Scenes.Count == 0) {
                CustomLogger.LogWarning(shouldLogsInConsole,
                    "[SceneBootstrapper] LoadMode is SceneGroup but no BootstrapSceneGroup (or it has no scenes) is assigned - nothing will be loaded.");
                return;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();

            foreach (var sceneData in group.Scenes) {
                string path = sceneData.Reference?.GetScenePath();
                if (string.IsNullOrEmpty(path)) {
                    CustomLogger.LogWarning(shouldLogsInConsole,
                        $"[SceneBootstrapper] Skipping scene group entry '{sceneData.Reference?.SceneName}' - no valid scene path.");
                    continue;
                }

                if (IsSceneOpen(path)) {
                    CustomLogger.Log(shouldLogsInConsole, $"[SceneBootstrapper] '{path}' is already open - not loading a duplicate.");
                    continue;
                }

                LoadScenePath(path);
            }

            EditorSceneManager.SetActiveScene(activeScene);
            CustomLogger.Log(shouldLogsInConsole,
                $"[SceneBootstrapper] Bootstrap scene group loaded ({loadedByUsPaths.Count} scene(s) opened by us).");
        }

        private static void TryLoadBootstrapSceneAdditively() {
            string bootstrapPath = BootstrapScenePath;
            CustomLogger.Log(shouldLogsInConsole, $"[SceneBootstrapper] ExitingEditMode. Resolved bootstrap scene path: '{bootstrapPath}'");

            if (string.IsNullOrEmpty(bootstrapPath)) {
                CustomLogger.LogWarning(shouldLogsInConsole, "[SceneBootstrapper] No bootstrap scene assigned in SceneBootstrapSettings " +
                                                              "(Bootstrapper/Select Settings Asset) - nothing will be loaded.");
                return;
            }

            if (IsSceneOpen(bootstrapPath)) {
                CustomLogger.Log(shouldLogsInConsole, "[SceneBootstrapper] Bootstrap scene is already open - not loading a duplicate.");
                return;
            }

            Scene activeScene = EditorSceneManager.GetActiveScene();
            CustomLogger.Log(shouldLogsInConsole,
                $"[SceneBootstrapper] Active scene before load: '{activeScene.path}'. Scene count before load: {SceneManager.sceneCount}. Opening bootstrap scene additively...");

            if (!LoadScenePath(bootstrapPath)) return;

            EditorSceneManager.SetActiveScene(activeScene);
            CustomLogger.Log(shouldLogsInConsole,
                $"[SceneBootstrapper] Bootstrap scene loaded additively. Scene count after load: {SceneManager.sceneCount}. Active scene restored to: {activeScene.path}");
        }

        // Opens a single scene path additively and records it for later cleanup. Returns false on failure.
        private static bool LoadScenePath(string path) {
            Scene loadedScene;
            try {
                loadedScene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            catch (System.Exception e) {
                CustomLogger.LogError(shouldLogsInConsole, $"[SceneBootstrapper] EditorSceneManager.OpenScene threw for '{path}': {e}");
                return false;
            }

            if (!loadedScene.IsValid()) {
                CustomLogger.LogError(shouldLogsInConsole,
                    $"[SceneBootstrapper] OpenScene returned an INVALID scene for path '{path}'. " +
                    "Check the path is correct and the scene file still exists at that location.");
                return false;
            }

            loadedByUsPaths.Add(path);
            return true;
        }

        private static void TryUnloadBootstrapContent() {
            if (loadedByUsPaths.Count == 0) {
                CustomLogger.Log(shouldLogsInConsole,
                    "[SceneBootstrapper] EnteredEditMode. No bootstrap content was loaded by us - nothing to unload.");
                return;
            }

            foreach (string path in loadedByUsPaths) {
                UnloadScenePath(path);
            }

            loadedByUsPaths.Clear();
        }

        private static void UnloadScenePath(string path) {
            if (string.IsNullOrEmpty(path)) return;

            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded) {
                EditorSceneManager.CloseScene(scene, true);
                CustomLogger.Log(shouldLogsInConsole, $"[SceneBootstrapper] Unloaded '{path}' on return to Edit mode.");
            } else {
                CustomLogger.LogWarning(shouldLogsInConsole,
                    $"[SceneBootstrapper] Expected to unload '{path}' but it wasn't valid/loaded.");
            }
        }

        private static bool IsSceneOpen(string scenePath) {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                if (SceneManager.GetSceneAt(i).path == scenePath) {
                    return true;
                }
            }

            return false;
        }

        [MenuItem(k_LoadBootstrapMenu)] private static void EnableBootstrapper() => ShouldLoadBootstrapScene = true;

        [MenuItem(k_LoadBootstrapMenu, true)]
        private static bool ValidateEnableBootstrapper() => !ShouldLoadBootstrapScene;

        [MenuItem(k_DontLoadBootstrapMenu)]
        private static void DisableBootstrapper() => ShouldLoadBootstrapScene = false;

        [MenuItem(k_DontLoadBootstrapMenu, true)]
        private static bool ValidateDisableBootstrapper() => ShouldLoadBootstrapScene;

        // ── Debug Menu ──────────────────────────────────────────────────

        [MenuItem("Bootstrapper/Debug/Log Resolved Bootstrap Scene Path")]
        private static void LogResolvedPath() {
            CustomLogger.Log(shouldLogsInConsole, $"[SceneBootstrapper] BootstrapScenePath resolves to: '{BootstrapScenePath}'");
        }

        [MenuItem("Bootstrapper/Debug/Log SceneBootstrapSettings Status")]
        private static void LogSettingsStatus() {
            SceneBootstrapSettings settings = SceneBootstrapSettings.Instance;
            string assetPath = AssetDatabase.GetAssetPath(settings);
            string sceneName = settings.BootstrapScene?.SceneName;
            string scenePath = settings.BootstrapScene?.GetScenePath();

            CustomLogger.Log(shouldLogsInConsole,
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
                sb.AppendLine($"  [{i}] '{s.name}' path='{s.path}' isLoaded={s.isLoaded} rootCount={s.rootCount}{(isActive ? "  <-- ACTIVE" : "")}");
            }

            CustomLogger.Log(shouldLogsInConsole, sb.ToString());
        }

        [MenuItem("Bootstrapper/Debug/Ping Bootstrap Scene Asset")]
        private static void PingBootstrapSceneAsset() {
            string path = BootstrapScenePath;

            if (string.IsNullOrEmpty(path)) {
                CustomLogger.LogWarning(shouldLogsInConsole, "[SceneBootstrapper] Cannot ping - BootstrapScenePath is empty.");
                return;
            }

            Object sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (sceneAsset == null) {
                CustomLogger.LogError(shouldLogsInConsole,
                    $"[SceneBootstrapper] No SceneAsset found at path '{path}'. It may have been moved/deleted.");
                return;
            }

            Selection.activeObject = sceneAsset;
            EditorGUIUtility.PingObject(sceneAsset);
            CustomLogger.Log(shouldLogsInConsole, $"[SceneBootstrapper] Pinged bootstrap scene asset at '{path}'.");
        }

        [MenuItem("Bootstrapper/Debug/Force Load Bootstrap Scene Now")]
        private static void ForceLoadBootstrapSceneNow() {
            CustomLogger.Log(shouldLogsInConsole, "[SceneBootstrapper] Manual force-load triggered (outside Play mode transition).");
            TryLoadBootstrapContentAdditively();
        }

        [MenuItem("Bootstrapper/Debug/Force Load Bootstrap Scene Now", true)]
        private static bool ValidateForceLoadBootstrapSceneNow() => !EditorApplication.isPlaying;

        [MenuItem("Bootstrapper/Debug/Force Unload Bootstrap Scene Now")]
        private static void ForceUnloadBootstrapSceneNow() {
            if (loadedByUsPaths.Count == 0) {
                CustomLogger.LogWarning(shouldLogsInConsole, "[SceneBootstrapper] No bootstrap content is currently tracked as loaded by us.");
                return;
            }

            if (SceneManager.sceneCount <= loadedByUsPaths.Count) {
                CustomLogger.LogWarning(shouldLogsInConsole,
                    "[SceneBootstrapper] Refusing to unload - it would close every open scene.");
                return;
            }

            TryUnloadBootstrapContent();
            CustomLogger.Log(shouldLogsInConsole, "[SceneBootstrapper] Manually force-unloaded bootstrap content.");
        }

        [MenuItem("Bootstrapper/Debug/Toggle Verbose Logging")]
        private static void ToggleVerboseLogging() {
            shouldLogsInConsole = !shouldLogsInConsole;
            Debug.Log($"[SceneBootstrapper] Verbose logging is now {(shouldLogsInConsole ? "ON" : "OFF")}.");
        }
    }
}