using System;
using System.Threading.Tasks;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.SceneSystem {
    public enum SceneLoaderMode { SceneGroup, SingleScene }

    /// <summary>
    /// Loads and unloads scenes - either as a SceneGroup or a single scene, per Load Mode.
    /// Progress is exposed as a pollable value (LoadProgress) rather than pushed via a callback -
    /// read it from Update() in a loading screen, progress bar, etc. Lifecycle events (started,
    /// per-scene loaded/unloaded, completed) are forwarded from the internal SceneGroupManager so
    /// listeners never need a reference to it directly. Contains no UI or animation logic.
    /// </summary>
    [AddComponentMenu("Blackbox/Scenes/Scene Loader")]
    public class SceneLoader : MonoBehaviour {
        #region Inspector
        [Title("Settings"), Space(5)]
        [Header("Load Mode")]
        [SerializeField] private SceneLoaderMode loadMode = SceneLoaderMode.SingleScene;

        [ShowIf("loadMode", SceneLoaderMode.SceneGroup)]
        [Header("Scene Groups"), Tooltip("Used when Load Mode is Scene Group.")]
        [SerializeField] private SceneGroup[] sceneGroups;

        [ShowIf("loadMode", SceneLoaderMode.SingleScene)]
        [Header("Single Scene"), Tooltip("Used when Load Mode is Single Scene.")]
        [SerializeField] private SceneField singleScene;
        #endregion

        #region Private Fields
        private readonly SceneGroupManager manager = new SceneGroupManager();
        private readonly PullProgress loadProgress = new PullProgress();
        #endregion

        #region Events
        public event Action OnLoadStarted = delegate { };
        public event Action<string> OnSceneLoaded = delegate { };
        public event Action<string> OnSceneUnloaded = delegate { };
        public event Action OnLoadCompleted = delegate { };
        #endregion

        #region Unity Lifecycle
        private void OnEnable() {
            manager.OnSceneLoaded += HandleSceneLoaded;
            manager.OnSceneUnloaded += HandleSceneUnloaded;
            manager.OnSceneGroupLoaded += HandleLoadCompleted;
        }

        private void OnDisable() {
            manager.OnSceneLoaded -= HandleSceneLoaded;
            manager.OnSceneUnloaded -= HandleSceneUnloaded;
            manager.OnSceneGroupLoaded -= HandleLoadCompleted;
        }
        #endregion

        #region Public API
        /// <summary>Current progress [0-1] of an in-flight load. Defaults to 0 when nothing is loading.</summary>
        public float LoadProgress => loadProgress.Value;

        /// <summary>
        /// Loads according to the configured Load Mode - the scene group at groupIndex,
        /// or the assigned single scene (groupIndex is ignored for Single Scene mode).
        /// </summary>
        public async Task Load(int groupIndex = 0) {
            if (loadMode == SceneLoaderMode.SingleScene) {
                await LoadSingleScene();
            } else {
                await LoadSceneGroup(groupIndex);
            }
        }

        public async Task LoadSceneGroup(int index) {
            if (index < 0 || index >= sceneGroups.Length) {
                CustomLogger.LogError(true,$"Invalid scene group index: {index}");
                return;
            }

            loadProgress.Reset();
            OnLoadStarted?.Invoke();
            await manager.LoadScenes(sceneGroups[index], loadProgress);
        }

        public async Task LoadSingleScene() {
            if (singleScene == null || string.IsNullOrEmpty(singleScene.SceneName)) {
                CustomLogger.LogError(true,"SceneLoader: No single scene assigned.");
                return;
            }

            loadProgress.Reset();
            OnLoadStarted?.Invoke();
            await manager.LoadSingleScene(singleScene.SceneName, loadProgress);
        }

        public async Task Unload() => await manager.UnloadScenes();
        #endregion

        #region Private API
        private void HandleSceneLoaded(string sceneName) => OnSceneLoaded?.Invoke(sceneName);
        private void HandleSceneUnloaded(string sceneName) => OnSceneUnloaded?.Invoke(sceneName);
        private void HandleLoadCompleted() => OnLoadCompleted?.Invoke();
        #endregion

        #region Nested Types
        /// <summary>
        /// IProgress&lt;float&gt; implementation that stores the last reported value instead of
        /// invoking a callback. Lets callers pull LoadProgress on their own schedule instead of
        /// subscribing to a push event - keeps SceneLoader from needing to know who's listening.
        /// </summary>
        private class PullProgress : IProgress<float> {
            public float Value { get; private set; }
            public void Report(float value) => Value = value;
            public void Reset() => Value = 0f;
        }
        #endregion
    }
}