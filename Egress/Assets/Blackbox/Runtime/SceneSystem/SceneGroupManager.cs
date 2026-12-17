using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blackbox.Core.Logger;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.SceneSystem {
    public class SceneGroupManager {
        #region Events

        public event Action<string> OnSceneLoaded = delegate { };
        public event Action<string> OnSceneUnloaded = delegate { };
        public event Action OnSceneGroupLoaded = delegate { };

        #endregion

        #region Addressables

#if UNITY_ADDRESSABLES_EXIST
        private readonly AsyncOperationHandleGroup handleGroup =
            new AsyncOperationHandleGroup(10);
#endif

        #endregion

        #region Load Scene Group

        public Task LoadScenes(
            SceneGroup group,
            IProgress<float> progress,
            bool reloadDupScenes = false) {
            return LoadScenes(
                group,
                progress,
                SceneManager.GetActiveScene(),
                reloadDupScenes
            );
        }

        public Task LoadScenes(SceneGroup group, IProgress<float> progress, Scene persistentScene, bool reloadDupScenes = false) {
            return LoadScenes(
                group,
                progress,
                new[] { persistentScene },
                reloadDupScenes
            );
        }

        /// <summary>
        /// Loads a scene group while preserving specified scenes.
        /// </summary>
        public async Task LoadScenes(SceneGroup group, IProgress<float> progress, Scene[] persistentScenes, bool reloadDupScenes = false) {
            // Validate before unloading anything.
            if (!ValidateGroup(group))
                return;

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(
                    true,
                    "SceneGroupManager: No valid persistent scene supplied."
                );

                return;
            }

            progress?.Report(0f);

            await UnloadScenes(persistentScenes);

            var loadedScenes = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.IsValid() && scene.isLoaded) {
                    loadedScenes.Add(scene.name);
                }
            }

            var operationGroup =
                new AsyncOperationGroup(group.Scenes.Count);

            var requestedScenes =
                new List<string>(group.Scenes.Count);

#if UNITY_ADDRESSABLES_EXIST
            handleGroup.handles.RemoveAll(
                handle => !handle.IsValid()
            );
#endif

            for (int i = 0; i < group.Scenes.Count; i++) {
                SceneData sceneData = group.Scenes[i];

                string sceneName = sceneData.Name;

                if (!reloadDupScenes &&
                    loadedScenes.Contains(sceneName)) {
                    continue;
                }

                if (sceneData.Reference.SceneState == SceneState.Regular) {
                    AsyncOperation operation =
                        SceneManager.LoadSceneAsync(
                            sceneName,
                            LoadSceneMode.Additive
                        );

                    if (operation != null) {
                        operationGroup.Operations.Add(operation);
                        requestedScenes.Add(sceneName);
                    }
                }

#if UNITY_ADDRESSABLES_EXIST
                else if (sceneData.Reference.SceneState == SceneState.Addressable)
                {
                    var handle = Addressables.LoadSceneAsync(
                        sceneData.Reference.GetPathOrAddress(),
                        LoadSceneMode.Additive
                    );

                    handleGroup.handles.Add(handle);
                    requestedScenes.Add(sceneName);
                }
#endif
            }

            // Wait for scene loading operations.
            while (!operationGroup.IsDone
#if UNITY_ADDRESSABLES_EXIST
                   || !handleGroup.IsDone
#endif
                  ) {
                float progressValue = operationGroup.Progress;

#if UNITY_ADDRESSABLES_EXIST
                bool hasRegularOperations =
                    operationGroup.Operations.Count > 0;

                bool hasAddressableOperations =
                    handleGroup.handles.Count > 0;

                if (hasRegularOperations && hasAddressableOperations)
                {
                    progressValue =
                        (operationGroup.Progress +
                         handleGroup.Progress) / 2f;
                }
                else if (hasAddressableOperations)
                {
                    progressValue = handleGroup.Progress;
                }
#endif

                progress?.Report(progressValue);

                await Task.Delay(100);
            }

            // Notify after loading completes.
            foreach (string sceneName in requestedScenes) {
                Scene scene =
                    SceneManager.GetSceneByName(sceneName);

                if (scene.IsValid() && scene.isLoaded) {
                    OnSceneLoaded.Invoke(sceneName);
                }
                else {
                    CustomLogger.LogWarning(
                        true,
                        $"SceneGroupManager: Scene '{sceneName}' was not found after loading."
                    );
                }
            }

            // Resolve the active scene.
            if (TryResolveActiveScene(group, out Scene activeScene)) {
                if (!SceneManager.SetActiveScene(activeScene)) {
                    CustomLogger.LogError(
                        true,
                        $"SceneGroupManager: Failed to activate '{activeScene.name}'."
                    );
                }
            }
            else {
                CustomLogger.LogError(
                    true,
                    "SceneGroupManager: Could not resolve a valid active scene for this group."
                );
            }

            progress?.Report(1f);

            OnSceneGroupLoaded.Invoke();
        }

        #endregion

        #region Load Single Scene

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, bool reloadIfAlreadyLoaded = false) {
            return LoadSingleScene(
                sceneName,
                progress,
                SceneManager.GetActiveScene(),
                reloadIfAlreadyLoaded
            );
        }

        public Task LoadSingleScene(string sceneName, IProgress<float> progress, Scene persistentScene, bool reloadIfAlreadyLoaded = false) {
            return LoadSingleScene(
                sceneName,
                progress,
                new[] { persistentScene },
                reloadIfAlreadyLoaded
            );
        }

        public async Task LoadSingleScene(string sceneName, IProgress<float> progress, Scene[] persistentScenes, bool reloadIfAlreadyLoaded = false) {
            if (string.IsNullOrWhiteSpace(sceneName)) {
                CustomLogger.LogError(
                    true,
                    "SceneGroupManager: Cannot load an empty scene name."
                );

                return;
            }

            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(
                    true,
                    "SceneGroupManager: No valid persistent scene supplied."
                );

                return;
            }

            progress?.Report(0f);

            await UnloadScenes(persistentScenes);

            bool alreadyLoaded = false;

            for (int i = 0; i < SceneManager.sceneCount; i++) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (scene.IsValid() &&
                    scene.isLoaded &&
                    string.Equals(
                        scene.name,
                        sceneName,
                        StringComparison.OrdinalIgnoreCase)) {
                    alreadyLoaded = true;
                    break;
                }
            }

            var operationGroup = new AsyncOperationGroup(1);

            bool requestedLoad = false;

            if (reloadIfAlreadyLoaded || !alreadyLoaded) {
                AsyncOperation operation =
                    SceneManager.LoadSceneAsync(
                        sceneName,
                        LoadSceneMode.Additive
                    );

                if (operation != null) {
                    operationGroup.Operations.Add(operation);
                    requestedLoad = true;
                }
            }

            while (!operationGroup.IsDone) {
                progress?.Report(operationGroup.Progress);

                await Task.Delay(100);
            }

            Scene loadedScene =
                SceneManager.GetSceneByName(sceneName);

            if (loadedScene.IsValid() && loadedScene.isLoaded) {
                SceneManager.SetActiveScene(loadedScene);

                if (requestedLoad) {
                    OnSceneLoaded.Invoke(sceneName);
                }
            }
            else {
                CustomLogger.LogError(
                    true,
                    $"SceneGroupManager: Failed to load '{sceneName}'."
                );
            }

            progress?.Report(1f);

            OnSceneGroupLoaded.Invoke();
        }

        #endregion

        #region Unload Scenes

        public Task UnloadScenes() {
            return UnloadScenes(SceneManager.GetActiveScene());
        }

        public Task UnloadScenes(Scene persistentScene) {
            return UnloadScenes(new[] { persistentScene });
        }

        /// <summary>
        /// Unloads every loaded scene except the protected scenes.
        /// </summary>
        public async Task UnloadScenes(Scene[] persistentScenes) {
            if (!HasValidPersistentScene(persistentScenes)) {
                CustomLogger.LogError(
                    true,
                    "SceneGroupManager: No valid persistent scene available. Aborting unload."
                );

                return;
            }

            var scenesToUnload = new List<Scene>();
            var namesToUnload = new List<string>();

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--) {
                Scene scene = SceneManager.GetSceneAt(i);

                if (!scene.IsValid() || !scene.isLoaded)
                    continue;

                if (IsProtectedScene(scene, persistentScenes))
                    continue;

                scenesToUnload.Add(scene);
                namesToUnload.Add(scene.name);
            }

            var operationGroup =
                new AsyncOperationGroup(scenesToUnload.Count);

            var requestedUnloads =
                new List<string>(scenesToUnload.Count);

            for (int i = 0; i < scenesToUnload.Count; i++) {
                AsyncOperation operation =
                    SceneManager.UnloadSceneAsync(scenesToUnload[i]);

                if (operation != null) {
                    operationGroup.Operations.Add(operation);
                    requestedUnloads.Add(namesToUnload[i]);
                }
            }

#if UNITY_ADDRESSABLES_EXIST
            foreach (var handle in handleGroup.handles)
            {
                if (handle.IsValid())
                {
                    Addressables.UnloadSceneAsync(handle);
                }
            }

            handleGroup.handles.Clear();
#endif

            while (!operationGroup.IsDone) {
                await Task.Delay(100);
            }

            foreach (string sceneName in requestedUnloads) {
                OnSceneUnloaded.Invoke(sceneName);
            }

            await Resources.UnloadUnusedAssets();
        }

        #endregion

        #region Validation

        private static bool ValidateGroup(SceneGroup group) {
            if (group == null) {
                CustomLogger.LogError(
                    true,
                    "SceneGroupManager: Scene group is null."
                );

                return false;
            }

            bool valid = group.Validate(
                out List<string> errors,
                out List<string> warnings
            );

            foreach (string error in errors) {
                CustomLogger.LogError(
                    true,
                    $"SceneGroup '{group.groupName}': {error}"
                );
            }

            foreach (string warning in warnings) {
                CustomLogger.LogWarning(
                    true,
                    $"SceneGroup '{group.groupName}': {warning}"
                );
            }

            return valid;
        }

        #endregion

        #region Active Scene Resolution

        /// <summary>
        /// Uses the explicitly designated ActiveScene.
        /// If none is designated, selects the first valid
        /// scene in the configured group order.
        /// </summary>
        private static bool TryResolveActiveScene(SceneGroup group, out Scene activeScene) {
            activeScene = default;

            string activeSceneName =
                group.FindSceneNameByType(SceneType.ActiveScene);

            if (!string.IsNullOrWhiteSpace(activeSceneName)) {
                activeScene =
                    SceneManager.GetSceneByName(activeSceneName);

                return activeScene.IsValid() &&
                       activeScene.isLoaded;
            }

            // Deterministic fallback: first valid configured scene.
            for (int i = 0; i < group.Scenes.Count; i++) {
                SceneData data = group.Scenes[i];

                if (data == null ||
                    string.IsNullOrWhiteSpace(data.Name)) {
                    continue;
                }

                Scene candidate =
                    SceneManager.GetSceneByName(data.Name);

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
                if (scenes[i].IsValid() && scenes[i].isLoaded) {
                    return true;
                }
            }

            return false;
        }

        private static bool IsProtectedScene(
            Scene scene,
            Scene[] persistentScenes) {
            if (persistentScenes == null)
                return false;

            for (int i = 0; i < persistentScenes.Length; i++) {
                Scene persistentScene = persistentScenes[i];

                if (!persistentScene.IsValid() ||
                    !persistentScene.isLoaded) {
                    continue;
                }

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
                if (Operations.Count == 0)
                    return 1f;

                float total = 0f;

                for (int i = 0; i < Operations.Count; i++) {
                    if (Operations[i] != null) {
                        total += Operations[i].progress;
                    }
                }

                return total / Operations.Count;
            }
        }

        public bool IsDone {
            get {
                for (int i = 0; i < Operations.Count; i++) {
                    AsyncOperation operation = Operations[i];

                    if (operation != null && !operation.isDone)
                        return false;
                }

                return true;
            }
        }

        public AsyncOperationGroup(int initialCapacity) {
            Operations =
                new List<AsyncOperation>(initialCapacity);
        }
    }

    #endregion
}