
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.SceneSystem {
    /// <summary>
    /// Handles asynchronous scene loading, unloading and transitions.
    ///
    /// Scene configuration is supplied by the caller.
    /// The loader does not own scene references or scene groups.
    /// </summary>
    public sealed class SceneLoader : IDisposable {
        #region Constants

        private const float UNLOAD_SCENES_END = 0.20f;
        private const float CLEANUP_END = 0.25f;
        private const float LOAD_SCENES_END = 0.85f;
        private const float ACTIVE_SCENE_END = 0.95f;
        private const float TRANSITION_END = 1f;

        #endregion

        #region Private Fields

        private readonly object _transitionLock = new object();

        private CancellationTokenSource _transitionCancellation;

        private bool _isTransitioning;
        private bool _isDisposed;

        private float _progress;

        #endregion

        #region Properties

        public bool IsTransitioning => _isTransitioning;

        public float Progress => _progress;

        #endregion

        #region Events

        public event Action OnTransitionStarted = delegate { };
        public event Action<float> OnProgressChanged = delegate { };
        public event Action<string> OnSceneLoaded = delegate { };
        public event Action<string> OnSceneUnloaded = delegate { };
        public event Action OnTransitionCompleted = delegate { };
        public event Action OnTransitionCanceled = delegate { };

        #endregion

        #region Public API

        /// <summary>
        /// Loads one scene additively.
        /// The caller specifies which scenes must remain loaded.
        /// </summary>
        public Task LoadSceneAsync(string sceneName, Scene[] persistentScenes, bool reloadIfAlreadyLoaded = false, CancellationToken cancellationToken = default) {
            return ExecuteTransitionAsync(
                "Load Scene",
                cancellationToken,
                token => LoadSingleSceneInternal(sceneName, persistentScenes, reloadIfAlreadyLoaded, token)
            );
        }

        /// <summary>
        /// Loads all scenes configured in a SceneGroup.
        /// The caller owns and supplies the group data.
        /// </summary>
        public Task LoadSceneGroupAsync(SceneGroup group, Scene[] persistentScenes, bool reloadDuplicateScenes = false, CancellationToken cancellationToken = default) {
            return ExecuteTransitionAsync(
                "Load Scene Group",
                cancellationToken,
                token => LoadSceneGroupInternal(group, persistentScenes, reloadDuplicateScenes, token)
            );
        }

        /// <summary>
        /// Unloads all loaded scenes except the protected scenes.
        /// </summary>
        public Task UnloadScenesAsync(Scene[] persistentScenes, CancellationToken cancellationToken = default) {
            return ExecuteTransitionAsync(
                "Unload Scenes",
                cancellationToken,
                async token => {
                    if (!HasValidPersistentScene(persistentScenes)) {
                        CustomLogger.LogError(true, "SceneLoader: No valid persistent scene supplied.");
                        return false;
                    }

                    await UnloadScenesInternal(persistentScenes, token, 0f, 0.9f, 0.9f, TRANSITION_END);

                    return true;
                }
            );
        }

        /// <summary>
        /// Requests cancellation of the current transition.
        /// Already-started Unity operations are allowed to finish.
        /// </summary>
        public void CancelTransition() {
            CancellationTokenSource cancellation;

            lock (_transitionLock) {
                cancellation = _transitionCancellation;
            }

            cancellation?.Cancel();
        }

        /// <summary>
        /// Cancels an active transition and prevents new transitions.
        /// </summary>
        public void Dispose() {
            CancellationTokenSource cancellation;

            lock (_transitionLock) {
                if (_isDisposed)
                    return;

                _isDisposed = true;
                cancellation = _transitionCancellation;
            }

            cancellation?.Cancel();
        }

        #endregion

        #region Transition Management

        private async Task ExecuteTransitionAsync(string operation, CancellationToken cancellationToken, Func<CancellationToken, Task<bool>> transition) {
            CancellationTokenSource transitionCancellation = BeginTransition(operation, cancellationToken);

            try {
                ReportProgress(0f);
                OnTransitionStarted.Invoke();

                bool completed = await transition(transitionCancellation.Token);

                if (!completed)
                    return;

                ReportProgress(TRANSITION_END);
                OnTransitionCompleted.Invoke();
            }
            catch (OperationCanceledException) {
                OnTransitionCanceled.Invoke();
                throw;
            }
            finally {
                EndTransition(transitionCancellation);
            }
        }

        private CancellationTokenSource BeginTransition(string operation, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();

            lock (_transitionLock) {
                if (_isDisposed)
                    throw new ObjectDisposedException(nameof(SceneLoader));

                if (_isTransitioning) {
                    CustomLogger.LogWarning(true, $"SceneLoader: Cannot execute '{operation}'. Another transition is already running.");
                    throw new InvalidOperationException($"SceneLoader: Cannot execute '{operation}' while another transition is running.");
                }

                _transitionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _isTransitioning = true;

                return _transitionCancellation;
            }
        }

        private void EndTransition(CancellationTokenSource transitionCancellation) {
            lock (_transitionLock) {
                if (ReferenceEquals(_transitionCancellation, transitionCancellation)) {
                    _transitionCancellation = null;
                    _isTransitioning = false;
                }
            }

            transitionCancellation.Dispose();
        }

        private void ReportProgress(float value) {
            _progress = Mathf.Clamp01(value);
            OnProgressChanged.Invoke(_progress);
        }

        #endregion

        #region Load Scene Group

        private async Task<bool> LoadSceneGroupInternal(SceneGroup group, Scene[] persistentScenes, bool reloadDuplicateScenes, CancellationToken cancellationToken) {
            if (!ValidateGroup(group))
                return false;

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(true, "SceneLoader: No valid persistent scene supplied.");
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();

            await UnloadScenesInternal(
                persistentScenes,
                cancellationToken,
                0f,
                UNLOAD_SCENES_END,
                UNLOAD_SCENES_END,
                CLEANUP_END
            );

            HashSet<SceneHandle> existingSceneHandles = GetLoadedSceneHandles();

            var loadedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.IsValid() && scene.isLoaded)
                    loadedScenes.Add(scene.name);
            }

            var operations = new List<AsyncOperation>(group.Scenes.Count);
            var requestedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            bool transitionSucceeded = false;

            try {
                cancellationToken.ThrowIfCancellationRequested();

                for (int i = 0; i < group.Scenes.Count; i++) {
                    SceneData sceneData = group.Scenes[i];

                    if (sceneData == null || !sceneData.HasValidReference)
                        continue;

                    string sceneName = sceneData.Name;

                    if (!reloadDuplicateScenes && loadedScenes.Contains(sceneName))
                        continue;

                    AsyncOperation operation = LoadSceneAdditively(sceneName);

                    if (operation == null) {
                        CustomLogger.LogError(true, $"SceneLoader: Failed to start loading scene '{sceneName}'.");
                        continue;
                    }

                    operations.Add(operation);
                    requestedScenes.Add(sceneName);
                }

                await WaitForOperationsAsync(operations, CLEANUP_END, LOAD_SCENES_END);

                foreach (string sceneName in requestedScenes) {
                    if (TryGetLoadedScene(sceneName, existingSceneHandles, out Scene scene)) {
                        OnSceneLoaded.Invoke(sceneName);
                    }
                    else {
                        CustomLogger.LogWarning(true, $"SceneLoader: Scene '{sceneName}' was not found after loading.");
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                if (!TryResolveActiveScene(group, existingSceneHandles, out Scene activeScene)) {
                    CustomLogger.LogError(true, "SceneLoader: Could not resolve a valid active scene for this group.");
                    return false;
                }

                if (!SceneManager.SetActiveScene(activeScene)) {
                    CustomLogger.LogError(true, $"SceneLoader: Failed to activate '{activeScene.name}'.");
                    return false;
                }

                ReportProgress(ACTIVE_SCENE_END);

                transitionSucceeded = true;
                return true;
            }
            finally {
                if (!transitionSucceeded) {
                    await WaitForOperationsAsync(operations, 0f, 1f);
                    await UnloadNewScenesAsync(existingSceneHandles, requestedScenes, persistentScenes);
                }
            }
        }

        #endregion

        #region Load Single Scene

        private async Task<bool> LoadSingleSceneInternal(string sceneName, Scene[] persistentScenes, bool reloadIfAlreadyLoaded, CancellationToken cancellationToken) {
            if (string.IsNullOrWhiteSpace(sceneName)) {
                CustomLogger.LogError(true, "SceneLoader: Cannot load an empty scene name.");
                return false;
            }

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(true, "SceneLoader: No valid persistent scene supplied.");
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();

            await UnloadScenesInternal(
                persistentScenes,
                cancellationToken,
                0f,
                UNLOAD_SCENES_END,
                UNLOAD_SCENES_END,
                CLEANUP_END
            );

            HashSet<SceneHandle> existingSceneHandles = GetLoadedSceneHandles();

            var operations = new List<AsyncOperation>(1);
            var requestedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            bool transitionSucceeded = false;

            try {
                cancellationToken.ThrowIfCancellationRequested();

                bool alreadyLoaded = IsSceneLoaded(sceneName);

                if (reloadIfAlreadyLoaded || !alreadyLoaded) {
                    AsyncOperation operation = LoadSceneAdditively(sceneName);

                    if (operation == null) {
                        CustomLogger.LogError(true, $"SceneLoader: Failed to start loading scene '{sceneName}'.");
                        return false;
                    }

                    operations.Add(operation);
                    requestedScenes.Add(sceneName);
                }

                await WaitForOperationsAsync(operations, CLEANUP_END, LOAD_SCENES_END);

                if (requestedScenes.Count > 0 && TryGetLoadedScene(sceneName, existingSceneHandles, out Scene newlyLoadedScene))
                    OnSceneLoaded.Invoke(sceneName);

                cancellationToken.ThrowIfCancellationRequested();

                if (!TryGetLoadedScene(sceneName, existingSceneHandles, out Scene loadedScene)) {
                    CustomLogger.LogError(true, $"SceneLoader: Failed to load '{sceneName}'.");
                    return false;
                }

                if (!SceneManager.SetActiveScene(loadedScene)) {
                    CustomLogger.LogError(true, $"SceneLoader: Failed to activate '{sceneName}'.");
                    return false;
                }

                ReportProgress(ACTIVE_SCENE_END);

                transitionSucceeded = true;
                return true;
            }
            finally {
                if (!transitionSucceeded) {
                    await WaitForOperationsAsync(operations, 0f, 1f);
                    await UnloadNewScenesAsync(existingSceneHandles, requestedScenes, persistentScenes);
                }
            }
        }

        #endregion

        #region Unload Scenes

        private async Task UnloadScenesInternal(Scene[] persistentScenes, CancellationToken cancellationToken, float unloadStart, float unloadEnd, float cleanupStart, float cleanupEnd) {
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

            var operations = new List<AsyncOperation>(scenesToUnload.Count);
            var requestedUnloads = new List<string>(scenesToUnload.Count);

            for (int i = 0; i < scenesToUnload.Count; i++) {
                Scene scene = scenesToUnload[i];
                AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);

                if (operation != null) {
                    operations.Add(operation);
                    requestedUnloads.Add(scene.name);
                }
                else {
                    CustomLogger.LogWarning(true, $"SceneLoader: Could not start unloading scene '{scene.name}'.");
                }
            }

            // Unity operations cannot be canceled once started.
            // Let every unload finish before checking the token.
            await WaitForOperationsAsync(operations, unloadStart, unloadEnd);

            for (int i = 0; i < requestedUnloads.Count; i++)
                OnSceneUnloaded.Invoke(requestedUnloads[i]);

            AsyncOperation cleanupOperation = Resources.UnloadUnusedAssets();

            await WaitForOperationAsync(cleanupOperation, cleanupStart, cleanupEnd);

            cancellationToken.ThrowIfCancellationRequested();
        }

        #endregion

        #region Scene Loading Helpers

        /// <summary>
        /// Central scene loading boundary.
        /// Content Directory loading can be integrated here later.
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

        private static bool TryGetLoadedScene(string sceneName, HashSet<SceneHandle> existingSceneHandles, out Scene result) {
            result = default;
            Scene fallback = default;

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (!scene.IsValid() || !scene.isLoaded ||
                    !string.Equals(scene.name, sceneName, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                if (!existingSceneHandles.Contains(scene.handle)) {
                    result = scene;
                    return true;
                }

                fallback = scene;
            }

            if (fallback.IsValid() && fallback.isLoaded) {
                result = fallback;
                return true;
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

        private async Task WaitForOperationsAsync(List<AsyncOperation> operations, float progressStart, float progressEnd) {
            ReportProgress(progressStart);

            while (!AreOperationsDone(operations)) {
                float operationProgress = CalculateOperationProgress(operations);
                ReportProgress(Mathf.Lerp(progressStart, progressEnd, operationProgress));

                await Task.Yield();
            }

            ReportProgress(progressEnd);
        }

        private async Task WaitForOperationAsync(AsyncOperation operation, float progressStart, float progressEnd) {
            ReportProgress(progressStart);

            if (operation == null) {
                ReportProgress(progressEnd);
                return;
            }

            while (!operation.isDone) {
                ReportProgress(Mathf.Lerp(progressStart, progressEnd, Mathf.Clamp01(operation.progress)));
                await Task.Yield();
            }

            ReportProgress(progressEnd);
        }

        private static bool AreOperationsDone(List<AsyncOperation> operations) {
            for (int i = 0; i < operations.Count; i++) {
                if (operations[i] != null && !operations[i].isDone)
                    return false;
            }

            return true;
        }

        private static float CalculateOperationProgress(List<AsyncOperation> operations) {
            if (operations == null || operations.Count == 0)
                return 1f;

            float total = 0f;
            int count = 0;

            for (int i = 0; i < operations.Count; i++) {
                AsyncOperation operation = operations[i];

                if (operation == null)
                    continue;

                total += operation.isDone ? 1f : Mathf.Clamp01(operation.progress);
                count++;
            }

            return count == 0 ? 1f : total / count;
        }

        #endregion

        #region Cancellation Cleanup

        private async Task UnloadNewScenesAsync(HashSet<SceneHandle> existingSceneHandles, HashSet<string> requestedSceneNames, Scene[] persistentScenes) {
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

                var operations = new List<AsyncOperation>(scenesToUnload.Count);
                var requestedUnloads = new List<string>(scenesToUnload.Count);

                for (int i = 0; i < scenesToUnload.Count; i++) {
                    Scene scene = scenesToUnload[i];
                    AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);

                    if (operation != null) {
                        operations.Add(operation);
                        requestedUnloads.Add(scene.name);
                    }
                }

                await WaitForOperationsAsync(operations, 0f, 1f);

                for (int i = 0; i < requestedUnloads.Count; i++)
                    OnSceneUnloaded.Invoke(requestedUnloads[i]);

                await WaitForOperationAsync(Resources.UnloadUnusedAssets(), 0f, 1f);
            }
            catch (Exception exception) {
                CustomLogger.LogError(true, $"SceneLoader: Failed to clean up scenes after cancellation or failed transition. {exception}");
            }
        }

        #endregion

        #region Validation

        private static bool ValidateGroup(SceneGroup group) {
            if (group == null) {
                CustomLogger.LogError(true, "SceneLoader: Scene group is null.");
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

        private static bool TryResolveActiveScene(SceneGroup group, HashSet<SceneHandle> existingSceneHandles, out Scene activeScene) {
            activeScene = default;

            string activeSceneName = group.FindSceneNameByType(SceneType.ActiveScene);

            if (!string.IsNullOrWhiteSpace(activeSceneName))
                return TryGetLoadedScene(activeSceneName, existingSceneHandles, out activeScene);

            // Deterministic fallback: first valid configured scene.
            for (int i = 0; i < group.Scenes.Count; i++) {
                SceneData data = group.Scenes[i];

                if (data == null || string.IsNullOrWhiteSpace(data.Name))
                    continue;

                if (TryGetLoadedScene(data.Name, existingSceneHandles, out activeScene))
                    return true;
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
}
