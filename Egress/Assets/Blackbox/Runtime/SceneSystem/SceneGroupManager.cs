using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.SceneSystem {
    public class SceneGroupManager {
        #region Constants

        private const float UNLOAD_SCENES_END = 0.20f;
        private const float CLEANUP_END = 0.25f;
        private const float LOAD_SCENES_END = 0.85f;
        private const float ACTIVE_SCENE_END = 0.95f;
        private const float TRANSITION_END = 1f;

        #endregion

        #region Events

        public event Action<string> OnSceneLoaded = delegate { };
        public event Action<string> OnSceneUnloaded = delegate { };
        public event Action OnSceneGroupLoaded = delegate { };

        #endregion

        #region Load Scene Group

        public Task LoadScenes(SceneGroup group, IProgress<float> progress, bool reloadDupScenes = false) {
            return LoadScenes(group, progress, SceneManager.GetActiveScene(), reloadDupScenes, CancellationToken.None);
        }

        public Task LoadScenes(SceneGroup group, IProgress<float> progress, bool reloadDupScenes,
            CancellationToken cancellationToken) {
            return LoadScenes(group, progress, SceneManager.GetActiveScene(), reloadDupScenes, cancellationToken);
        }

        public Task LoadScenes(SceneGroup group, IProgress<float> progress, Scene persistentScene,
            bool reloadDupScenes = false) {
            return LoadScenes(group, progress, new[] { persistentScene }, reloadDupScenes, CancellationToken.None);
        }

        public Task LoadScenes(SceneGroup group, IProgress<float> progress, Scene persistentScene, bool reloadDupScenes,
            CancellationToken cancellationToken) {
            return LoadScenes(group, progress, new[] { persistentScene }, reloadDupScenes, cancellationToken);
        }

        public Task LoadScenes(SceneGroup group, IProgress<float> progress, Scene[] persistentScenes,
            bool reloadDupScenes = false) {
            return LoadScenes(group, progress, persistentScenes, reloadDupScenes, CancellationToken.None);
        }

        /// <summary>
        /// Loads a scene group while preserving specified scenes.
        /// </summary>
        public async Task LoadScenes(SceneGroup group, IProgress<float> progress, Scene[] persistentScenes,
            bool reloadDupScenes, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();

            if (!ValidateGroup(group))
                return;

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(true, "SceneGroupManager: No valid persistent scene supplied.");
                return;
            }

            progress?.Report(0f);

            // Unload existing scenes before loading the destination group.
            await UnloadScenesInternal(persistentScenes, progress, 0f, UNLOAD_SCENES_END, UNLOAD_SCENES_END,
                CLEANUP_END, cancellationToken);

            // Snapshot the scenes that must not be removed during cancellation cleanup.
            HashSet<SceneHandle> existingSceneHandles = GetLoadedSceneHandles();

            var loadedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.IsValid() && scene.isLoaded)
                    loadedScenes.Add(scene.name);
            }

            var operationGroup = new AsyncOperationGroup(group.Scenes.Count);
            var requestedScenes = new List<string>(group.Scenes.Count);

            try {
                cancellationToken.ThrowIfCancellationRequested();

                for (int i = 0; i < group.Scenes.Count; i++) {
                    SceneData sceneData = group.Scenes[i];

                    if (sceneData == null || !sceneData.HasValidReference)
                        continue;

                    string sceneName = sceneData.Name;

                    if (!reloadDupScenes && loadedScenes.Contains(sceneName))
                        continue;

                    AsyncOperation operation = LoadSceneAdditively(sceneName);

                    if (operation == null) {
                        CustomLogger.LogError(true, $"SceneGroupManager: Failed to start loading scene '{sceneName}'.");
                        continue;
                    }

                    operationGroup.Operations.Add(operation);
                    requestedScenes.Add(sceneName);
                }

                // Unity does not expose cancellation for an already-started AsyncOperation.
                // Always allow the current batch to finish before cleaning up.
                await WaitForOperationsAsync(operationGroup, progress, CLEANUP_END, LOAD_SCENES_END);

                for (int i = 0; i < requestedScenes.Count; i++) {
                    string sceneName = requestedScenes[i];
                    Scene scene = SceneManager.GetSceneByName(sceneName);

                    if (scene.IsValid() && scene.isLoaded) {
                        OnSceneLoaded.Invoke(sceneName);
                    }
                    else {
                        CustomLogger.LogWarning(true,
                            $"SceneGroupManager: Scene '{sceneName}' was not found after loading.");
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                if (!TryResolveActiveScene(group, out Scene activeScene)) {
                    CustomLogger.LogError(true,
                        "SceneGroupManager: Could not resolve a valid active scene for this group.");
                    return;
                }

                if (!SceneManager.SetActiveScene(activeScene)) {
                    CustomLogger.LogError(true, $"SceneGroupManager: Failed to activate '{activeScene.name}'.");
                    return;
                }

                progress?.Report(ACTIVE_SCENE_END);
                progress?.Report(TRANSITION_END);

                OnSceneGroupLoaded.Invoke();
            }
            catch (OperationCanceledException) {
                HashSet<string> requestedSceneNames
                    = new HashSet<string>(requestedScenes, StringComparer.OrdinalIgnoreCase);

                await WaitForOperationsAsync(operationGroup, null, 0f, 1f);
                await UnloadNewScenesAsync(existingSceneHandles, requestedSceneNames, persistentScenes);

                throw;
            }
        }

        #endregion

        #region Load Single Scene

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, bool reloadIfAlreadyLoaded = false) {
            return LoadSingleScene(sceneName, progress, SceneManager.GetActiveScene(), reloadIfAlreadyLoaded,
                CancellationToken.None);
        }

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, bool reloadIfAlreadyLoaded,
            CancellationToken cancellationToken) {
            return LoadSingleScene(sceneName, progress, SceneManager.GetActiveScene(), reloadIfAlreadyLoaded,
                cancellationToken);
        }

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, Scene persistentScene,
            bool reloadIfAlreadyLoaded = false) {
            return LoadSingleScene(sceneName, progress, new[] { persistentScene }, reloadIfAlreadyLoaded,
                CancellationToken.None);
        }

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, Scene persistentScene,
            bool reloadIfAlreadyLoaded, CancellationToken cancellationToken) {
            return LoadSingleScene(sceneName, progress, new[] { persistentScene }, reloadIfAlreadyLoaded,
                cancellationToken);
        }

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, Scene[] persistentScenes,
            bool reloadIfAlreadyLoaded = false) {
            return LoadSingleScene(sceneName, progress, persistentScenes, reloadIfAlreadyLoaded,
                CancellationToken.None);
        }

        public async Task LoadSingleScene(string sceneName, IProgress<float> progress, Scene[] persistentScenes,
            bool reloadIfAlreadyLoaded, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(sceneName)) {
                CustomLogger.LogError(true, "SceneGroupManager: Cannot load an empty scene name.");
                return;
            }

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(true, "SceneGroupManager: No valid persistent scene supplied.");
                return;
            }

            progress?.Report(0f);

            await UnloadScenesInternal(persistentScenes, progress, 0f, UNLOAD_SCENES_END, UNLOAD_SCENES_END,
                CLEANUP_END, cancellationToken);

            HashSet<SceneHandle> existingSceneHandles = GetLoadedSceneHandles();
            var operationGroup = new AsyncOperationGroup(1);
            var requestedSceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool requestedLoad = false;

            try {
                cancellationToken.ThrowIfCancellationRequested();

                bool alreadyLoaded = IsSceneLoaded(sceneName);

                if (reloadIfAlreadyLoaded || !alreadyLoaded) {
                    AsyncOperation operation = LoadSceneAdditively(sceneName);

                    if (operation == null) {
                        CustomLogger.LogError(true, $"SceneGroupManager: Failed to start loading scene '{sceneName}'.");
                        return;
                    }

                    operationGroup.Operations.Add(operation);
                    requestedSceneNames.Add(sceneName);
                    requestedLoad = true;
                }

                await WaitForOperationsAsync(operationGroup, progress, CLEANUP_END, LOAD_SCENES_END);

                if (requestedLoad)
                    OnSceneLoaded.Invoke(sceneName);

                cancellationToken.ThrowIfCancellationRequested();

                Scene loadedScene = SceneManager.GetSceneByName(sceneName);

                if (!loadedScene.IsValid() || !loadedScene.isLoaded) {
                    CustomLogger.LogError(true, $"SceneGroupManager: Failed to load '{sceneName}'.");
                    return;
                }

                if (!SceneManager.SetActiveScene(loadedScene)) {
                    CustomLogger.LogError(true, $"SceneGroupManager: Failed to activate '{sceneName}'.");
                    return;
                }

                progress?.Report(ACTIVE_SCENE_END);
                progress?.Report(TRANSITION_END);

                OnSceneGroupLoaded.Invoke();
            }
            catch (OperationCanceledException) {
                await WaitForOperationsAsync(operationGroup, null, 0f, 1f);
                await UnloadNewScenesAsync(existingSceneHandles, requestedSceneNames, persistentScenes);

                throw;
            }
        }

        #endregion

        #region Unload Scenes

        public Task UnloadScenes() {
            return UnloadScenes(SceneManager.GetActiveScene());
        }

        public Task UnloadScenes(Scene persistentScene) {
            return UnloadScenes(new[] { persistentScene });
        }

        public Task UnloadScenes(Scene[] persistentScenes) {
            return UnloadScenes(persistentScenes, null, CancellationToken.None);
        }

        public Task UnloadScenes(Scene[] persistentScenes, IProgress<float> progress) {
            return UnloadScenes(persistentScenes, progress, CancellationToken.None);
        }

        public Task UnloadScenes(Scene[] persistentScenes, CancellationToken cancellationToken) {
            return UnloadScenes(persistentScenes, null, cancellationToken);
        }

        public async Task UnloadScenes(Scene[] persistentScenes, IProgress<float> progress,
            CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(true, "SceneGroupManager: No valid persistent scene available. Aborting unload.");
                return;
            }

            progress?.Report(0f);

            await UnloadScenesInternal(persistentScenes, progress, 0f, 0.9f, 0.9f, 1f, cancellationToken);
        }

        private async Task UnloadScenesInternal(Scene[] persistentScenes, IProgress<float> progress, float unloadStart,
            float unloadEnd, float cleanupStart, float cleanupEnd, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();

            var scenesToUnload = new List<Scene>();

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (!scene.IsValid() || !scene.isLoaded)
                    continue;

                if (IsProtectedScene(scene, persistentScenes))
                    continue;

                scenesToUnload.Add(scene);
            }

            var operationGroup = new AsyncOperationGroup(scenesToUnload.Count);
            var requestedUnloads = new List<string>(scenesToUnload.Count);

            for (int i = 0; i < scenesToUnload.Count; i++) {
                Scene scene = scenesToUnload[i];
                AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);

                if (operation != null) {
                    operationGroup.Operations.Add(operation);
                    requestedUnloads.Add(scene.name);
                }
                else {
                    CustomLogger.LogWarning(true,
                        $"SceneGroupManager: Could not start unloading scene '{scene.name}'.");
                }
            }

            // An unload operation that has started must be allowed to finish.
            await WaitForOperationsAsync(operationGroup, progress, unloadStart, unloadEnd);

            for (int i = 0; i < requestedUnloads.Count; i++)
                OnSceneUnloaded.Invoke(requestedUnloads[i]);

            AsyncOperation cleanupOperation = Resources.UnloadUnusedAssets();

            await WaitForOperationAsync(cleanupOperation, progress, cleanupStart, cleanupEnd);

            // Cancellation is observed after the destructive phase is complete.
            cancellationToken.ThrowIfCancellationRequested();
        }

        #endregion

        #region Scene Loading Helpers

        /// <summary>
        /// Single entry point for additive scene loading.
        /// Content Directory scene loading can be integrated here later.
        /// </summary>
        private static AsyncOperation LoadSceneAdditively(string sceneName) {
            return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        }

        private static bool IsSceneLoaded(string sceneName) {
            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.IsValid() && scene.isLoaded &&
                    string.Equals(scene.name, sceneName, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        private static HashSet<SceneHandle> GetLoadedSceneHandles() {
            var handles = new HashSet<SceneHandle>();

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.IsValid() && scene.isLoaded)
                    handles.Add(scene.handle);
            }

            return handles;
        }

        #endregion

        #region Async Operation Helpers

        private static async Task WaitForOperationsAsync(AsyncOperationGroup operationGroup, IProgress<float> progress,
            float progressStart, float progressEnd) {
            progress?.Report(progressStart);

            while (!operationGroup.IsDone) {
                float currentProgress = Mathf.Lerp(progressStart, progressEnd, operationGroup.Progress);
                progress?.Report(currentProgress);

                await Task.Yield();
            }

            progress?.Report(progressEnd);
        }

        private static async Task WaitForOperationAsync(AsyncOperation operation, IProgress<float> progress,
            float progressStart, float progressEnd) {
            progress?.Report(progressStart);

            if (operation == null) {
                progress?.Report(progressEnd);
                return;
            }

            while (!operation.isDone) {
                float currentProgress = Mathf.Lerp(progressStart, progressEnd, Mathf.Clamp01(operation.progress));
                progress?.Report(currentProgress);

                await Task.Yield();
            }

            progress?.Report(progressEnd);
        }

        #endregion

        #region Cancellation Cleanup

        private async Task UnloadNewScenesAsync(HashSet<SceneHandle> existingSceneHandles,
            HashSet<string> requestedSceneNames, Scene[] persistentScenes) {
            try {
                var scenesToUnload = new List<Scene>();

                for (int i = SceneManager.sceneCount - 1; i >= 0; i--) {
                    Scene scene = SceneManager.GetSceneAt(i);

                    if (!scene.IsValid() || !scene.isLoaded)
                        continue;

                    if (existingSceneHandles.Contains(scene.handle))
                        continue;

                    if (!requestedSceneNames.Contains(scene.name))
                        continue;

                    if (IsProtectedScene(scene, persistentScenes))
                        continue;

                    scenesToUnload.Add(scene);
                }

                var operationGroup = new AsyncOperationGroup(scenesToUnload.Count);
                var requestedUnloads = new List<string>(scenesToUnload.Count);

                for (int i = 0; i < scenesToUnload.Count; i++) {
                    Scene scene = scenesToUnload[i];
                    AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);

                    if (operation != null) {
                        operationGroup.Operations.Add(operation);
                        requestedUnloads.Add(scene.name);
                    }
                }

                await WaitForOperationsAsync(operationGroup, null, 0f, 1f);

                for (int i = 0; i < requestedUnloads.Count; i++)
                    OnSceneUnloaded.Invoke(requestedUnloads[i]);

                await WaitForOperationAsync(Resources.UnloadUnusedAssets(), null, 0f, 1f);
            }
            catch (Exception exception) {
                CustomLogger.LogError(true,
                    $"SceneGroupManager: Failed to clean up scenes after cancellation. {exception.Message}");
            }
        }

        #endregion

        #region Validation

        private static bool ValidateGroup(SceneGroup group) {
            if (group == null) {
                CustomLogger.LogError(true, "SceneGroupManager: Scene group is null.");
                return false;
            }

            bool valid = group.Validate(out List<string> errors, out List<string> warnings);

            foreach (string error in errors)
                CustomLogger.LogError(true, $"SceneGroup '{group.groupName}': {error}");

            foreach (string warning in warnings)
                CustomLogger.LogWarning(true, $"SceneGroup '{group.groupName}': {warning}");

            return valid;
        }

        #endregion

        #region Active Scene Resolution

        private static bool TryResolveActiveScene(SceneGroup group, out Scene activeScene) {
            activeScene = default;

            string activeSceneName = group.FindSceneNameByType(SceneType.ActiveScene);

            if (!string.IsNullOrWhiteSpace(activeSceneName)) {
                activeScene = SceneManager.GetSceneByName(activeSceneName);
                return activeScene.IsValid() && activeScene.isLoaded;
            }

            // Deterministic fallback: first valid configured scene.
            for (int i = 0; i < group.Scenes.Count; i++) {
                SceneData data = group.Scenes[i];

                if (data == null || string.IsNullOrWhiteSpace(data.Name))
                    continue;

                Scene candidate = SceneManager.GetSceneByName(data.Name);

                if (candidate.IsValid() && candidate.isLoaded) {
                    activeScene = candidate;
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Persistent Scene Helpers

        private static bool HasValidPersistentScene(Scene[] scenes) {
            if (scenes == null || scenes.Length == 0)
                return false;

            for (int i = 0; i < scenes.Length; i++) {
                if (scenes[i].IsValid() && scenes[i].isLoaded)
                    return true;
            }

            return false;
        }

        private static bool IsProtectedScene(Scene scene, Scene[] persistentScenes) {
            if (persistentScenes == null)
                return false;

            for (int i = 0; i < persistentScenes.Length; i++) {
                Scene persistentScene = persistentScenes[i];

                if (!persistentScene.IsValid() || !persistentScene.isLoaded)
                    continue;

                if (scene == persistentScene)
                    return true;
            }

            return false;
        }

        #endregion
    }

    #region Async Operation Group

    public readonly struct AsyncOperationGroup {
        public readonly List<AsyncOperation> Operations;

        public float Progress {
            get {
                if (Operations == null || Operations.Count == 0)
                    return 1f;

                float total = 0f;
                int count = 0;

                for (int i = 0; i < Operations.Count; i++) {
                    AsyncOperation operation = Operations[i];

                    if (operation == null)
                        continue;

                    total += operation.isDone ? 1f : Mathf.Clamp01(operation.progress);
                    count++;
                }

                return count == 0 ? 1f : total / count;
            }
        }

        public bool IsDone {
            get {
                if (Operations == null)
                    return true;

                for (int i = 0; i < Operations.Count; i++) {
                    AsyncOperation operation = Operations[i];

                    if (operation != null && !operation.isDone)
                        return false;
                }

                return true;
            }
        }

        public AsyncOperationGroup(int initialCapacity) {
            Operations = new List<AsyncOperation>(initialCapacity);
        }
    }

    #endregion
}