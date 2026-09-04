using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_ADDRESSABLES_EXIST
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
#endif

namespace Blackbox.SceneSystem {
    public class SceneGroupManager {
        #region Events
        public event Action<string> OnSceneLoaded = delegate { };
        public event Action<string> OnSceneUnloaded = delegate { };
        public event Action OnSceneGroupLoaded = delegate { };
        #endregion
        
        #region Properties
        #if UNITY_ADDRESSABLES_EXIST
        private readonly AsyncOperationHandleGroup handleGroup = new AsyncOperationHandleGroup(10);
        #endif
        private SceneGroup activeSceneGroup;
        #endregion
        
        #region Public API
        public async Task LoadScenes(SceneGroup group, IProgress<float> progress, bool reloadDupScenes = false) {
            activeSceneGroup = group;
            var loadedScenes = new List<string>();

            await UnloadScenes();
            
            int sceneCount = SceneManager.sceneCount;
            for (var i = 0; i < sceneCount; i++) {
                loadedScenes.Add(SceneManager.GetSceneAt(i).name);
            }

            var totalScenesToLoad = activeSceneGroup.Scenes.Count;
            var operationGroup = new AsyncOperationGroup(totalScenesToLoad);
            
            for (var i = 0; i < totalScenesToLoad; i++) {
                var sceneData = group.Scenes[i];
                if (reloadDupScenes == false && loadedScenes.Contains(sceneData.Name)) {
                    continue;
                }

                if (sceneData.Reference.SceneState == SceneState.Regular) {
                    var operation = SceneManager.LoadSceneAsync(sceneData.Name, LoadSceneMode.Additive);
                    operationGroup.Operations.Add(operation);
                }
#if UNITY_ADDRESSABLES_EXIST
                else if (sceneData.Reference.SceneState == SceneState.Addressable) {
                    var sceneHandle = Addressables.LoadSceneAsync(
                        sceneData.Reference.GetPathOrAddress(), 
                        LoadSceneMode.Additive
                    );
                    handleGroup.handles.Add(sceneHandle);
                }
#endif
                OnSceneLoaded?.Invoke(sceneData.Name);
            }

            // Wait for both standard operations and addressable handles (if they exist)
            while (!operationGroup.IsDone 
#if UNITY_ADDRESSABLES_EXIST
                   || !handleGroup.IsDone
#endif
            ) {
                float progressValue = operationGroup.Progress;
#if UNITY_ADDRESSABLES_EXIST
                progressValue = (progressValue + handleGroup.Progress) / 2;
#endif
                progress?.Report(progressValue);
                await Task.Delay(100);
            }

            Scene activeScene = SceneManager.GetSceneByName(activeSceneGroup.FindSceneNameByType(SceneType.ActiveScene));

            if (activeScene.IsValid()) {
                SceneManager.SetActiveScene(activeScene);
            }
            
            OnSceneGroupLoaded?.Invoke();
        }

        /// <summary>
        /// Unloads all currently loaded scenes (except the active/Bootstrapper scene, same as LoadScenes)
        /// and additively loads a single named scene, setting it as the active scene.
        /// </summary>
        public async Task LoadSingleScene(string sceneName, IProgress<float> progress, bool reloadIfAlreadyLoaded = false) {
            activeSceneGroup = null;

            await UnloadScenes();

            var loadedScenes = new List<string>();
            int sceneCount = SceneManager.sceneCount;
            for (var i = 0; i < sceneCount; i++) {
                loadedScenes.Add(SceneManager.GetSceneAt(i).name);
            }

            var operationGroup = new AsyncOperationGroup(1);

            if (reloadIfAlreadyLoaded || !loadedScenes.Contains(sceneName)) {
                var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                operationGroup.Operations.Add(operation);
                OnSceneLoaded?.Invoke(sceneName);
            }

            while (!operationGroup.IsDone) {
                progress?.Report(operationGroup.Progress);
                await Task.Delay(100);
            }

            Scene loadedScene = SceneManager.GetSceneByName(sceneName);
            if (loadedScene.IsValid()) {
                SceneManager.SetActiveScene(loadedScene);
            }

            OnSceneGroupLoaded?.Invoke();
        }

        public async Task UnloadScenes() {
            var scenes = new List<string>();
            var activeSceneName = SceneManager.GetActiveScene().name;
            
            int sceneCount = SceneManager.sceneCount;
            for (var i = sceneCount - 1; i > 0; i--) {
                var sceneAt = SceneManager.GetSceneAt(i);
                if (!sceneAt.isLoaded) continue;
                
                var sceneName = sceneAt.name;
                if (sceneName.Equals(activeSceneName) || sceneName == "Bootstrapper") continue;
                
                scenes.Add(sceneName);
            }
            
            var operationGroup = new AsyncOperationGroup(scenes.Count);
            
            foreach (var scene in scenes) { 
                var operation = SceneManager.UnloadSceneAsync(scene);
                if (operation != null) operationGroup.Operations.Add(operation);
                OnSceneUnloaded.Invoke(scene);
            }

#if UNITY_ADDRESSABLES_EXIST
            foreach (var handle in handleGroup.handles) {
                if (handle.IsValid()) {
                    Addressables.UnloadSceneAsync(handle);
                }
            }
            handleGroup.handles.Clear();
#endif

            while (!operationGroup.IsDone) {
                await Task.Delay(100);
            }
            
            await Resources.UnloadUnusedAssets();
        }
        #endregion
    }

    // Helper structs (Wrapped in #if as needed)
    public readonly struct AsyncOperationGroup { 
        #region Public Fields
        public readonly List<AsyncOperation> Operations;
        public float Progress => Operations.Count == 0 ? 0 : Operations.Average(o => o.progress);
        public bool IsDone => Operations.All(o => o.isDone);
        public AsyncOperationGroup(int initialCapacity) { Operations = new List<AsyncOperation>(initialCapacity); }
        #endregion
    }

#if UNITY_ADDRESSABLES_EXIST
    public readonly struct AsyncOperationHandleGroup {
        public readonly List<AsyncOperationHandle<SceneInstance>> handles;
        public float Progress => handles.Count == 0 ? 0 : handles.Average(h => h.PercentComplete);
        public bool IsDone => handles.Count == 0 || handles.All(o => o.IsDone);
        public AsyncOperationHandleGroup(int initialCapacity) { handles = new List<AsyncOperationHandle<SceneInstance>>(initialCapacity); }
    }
#endif
}