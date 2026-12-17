using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.Bootstrapper;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Runtime.SceneSystem {
    public enum SceneLoaderMode {
        SceneGroup,
        SingleScene
    }

    /// <summary>
    /// Loads and unloads scenes using either a SceneGroup
    /// or a single configured scene.
    ///
    /// Preserves the persistent SystemsBootstrapper scene
    /// when available, with standalone loader support.
    /// </summary>
    [AddComponentMenu("Blackbox/Scenes/Scene Loader")]
    public class SceneLoader : MonoBehaviour {
        #region Inspector

        [Title("Settings"), Space(5)] [Header("Load Mode")] [SerializeField]
        private SceneLoaderMode loadMode = SceneLoaderMode.SingleScene;

        [ShowIf(nameof(loadMode), SceneLoaderMode.SceneGroup)]
        [Header("Scene Groups")]
        [Tooltip("Used when Load Mode is Scene Group.")]
        [SerializeField]
        private SceneGroup[] sceneGroups = Array.Empty<SceneGroup>();

        [ShowIf(nameof(loadMode), SceneLoaderMode.SingleScene)]
        [Header("Single Scene")]
        [Tooltip("Used when Load Mode is Single Scene.")]
        [SerializeField]
        private SceneField singleScene;

        #endregion

        #region Private Fields

        private readonly SceneGroupManager manager = new SceneGroupManager();
        private readonly PullProgress loadProgress = new PullProgress();
        private bool isTransitioning;

        #endregion

        #region Properties

        /// <summary>
        /// Current loading progress between 0 and 1.
        /// </summary>
        public float LoadProgress => loadProgress.Value;

        /// <summary>
        /// Indicates whether a transition is running.
        /// </summary>
        public bool IsTransitioning => isTransitioning;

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

        /// <summary>
        /// Loads according to the configured load mode.
        /// </summary>
        public async Task Load(int groupIndex = 0) {
            if (loadMode == SceneLoaderMode.SingleScene) {
                await LoadSingleScene();
            }
            else {
                await LoadSceneGroup(groupIndex);
            }
        }

        /// <summary>
        /// Loads a configured scene group by index.
        /// </summary>
        public async Task LoadSceneGroup(int index) {
            if (sceneGroups == null ||
                index < 0 ||
                index >= sceneGroups.Length) {
                CustomLogger.LogError(
                    true,
                    $"SceneLoader: Invalid scene group index: {index}."
                );

                return;
            }

            if (sceneGroups[index] == null) {
                CustomLogger.LogError(
                    true,
                    $"SceneLoader: Scene group at index {index} is null."
                );

                return;
            }

            if (!TryBeginTransition("Load Scene Group")) {
                return;
            }

            try {
                Scene[] persistentScenes = ResolvePersistentScenes();
                
                if (persistentScenes.Length == 0) {
                    return;
                }

                loadProgress.Reset();

                OnLoadStarted.Invoke();

                await manager.LoadScenes(sceneGroups[index], loadProgress, persistentScenes);
            }
            finally {
                EndTransition();
            }
        }

        /// <summary>
        /// Loads the configured single scene.
        /// </summary>
        public async Task LoadSingleScene() {
            if (singleScene == null ||
                string.IsNullOrWhiteSpace(singleScene.SceneName)) {
                CustomLogger.LogError(
                    true,
                    "SceneLoader: No valid single scene assigned."
                );

                return;
            }

            if (!TryBeginTransition("Load Single Scene")) {
                return;
            }

            try {
                Scene[] persistentScenes = ResolvePersistentScenes();

                if (persistentScenes.Length == 0) {
                    return;
                }

                loadProgress.Reset();

                OnLoadStarted.Invoke();

                await manager.LoadSingleScene(singleScene.SceneName, loadProgress, persistentScenes);
            }
            finally {
                EndTransition();
            }
        }

        /// <summary>
        /// Unloads all scenes except the resolved persistent scenes.
        /// </summary>
        public async Task Unload() {
            if (!TryBeginTransition("Unload Scenes")) {
                return;
            }

            try {
                Scene[] persistentScenes = ResolvePersistentScenes();

                if (persistentScenes.Length == 0) {
                    return;
                }

                await manager.UnloadScenes(persistentScenes);
            }
            finally {
                EndTransition();
            }
        }

        #endregion

        #region Persistent Scene Resolution

        /// <summary>
        /// Resolves the scenes that must remain loaded during
        /// a scene transition.
        ///
        /// The SystemsBootstrapper scene takes priority.
        /// The loader's host scene is also protected when it
        /// is different, preventing the loader from being
        /// destroyed while its asynchronous operation is running.
        ///
        /// If no SystemsBootstrapper exists, the loader's
        /// host scene is used as the standalone fallback.
        /// </summary>
        private Scene[] ResolvePersistentScenes() {
            var persistentScenes = new List<Scene>(2);

            SystemsBootstrapper bootstrapper = SystemsBootstrapper.TryGetInstance();

            if (bootstrapper != null) {
                Scene systemsScene =
                    bootstrapper.gameObject.scene;

                if (IsValidLoadedScene(systemsScene)) {
                    AddUniqueScene(
                        persistentScenes,
                        systemsScene
                    );
                }
                else {
                    CustomLogger.LogWarning(
                        true,
                        "SceneLoader: SystemsBootstrapper was found, but its scene is not valid or loaded."
                    );
                }
            }

            // Always protect the SceneLoader's host scene.
            Scene loaderScene = gameObject.scene;

            if (IsValidLoadedScene(loaderScene)) {
                bool alreadyProtected = false;

                for (int i = 0; i < persistentScenes.Count; i++) {
                    if (persistentScenes[i] == loaderScene) {
                        alreadyProtected = true;
                        break;
                    }
                }

                if (!alreadyProtected) {
                    if (bootstrapper != null) {
                        CustomLogger.LogWarning(
                            true,
                            "SceneLoader: The loader is not in the SystemsBootstrapper scene. Both scenes will be preserved. Consider hosting SceneLoader on a persistent system prefab."
                        );
                    }

                    AddUniqueScene(
                        persistentScenes,
                        loaderScene
                    );
                }
            }

            if (persistentScenes.Count == 0) {
                CustomLogger.LogError(
                    true,
                    "SceneLoader: Could not resolve a valid persistent scene. Transition aborted."
                );
            }

            return persistentScenes.ToArray();
        }

        private static bool IsValidLoadedScene(Scene scene) {
            return scene.IsValid() && scene.isLoaded;
        }

        private static void AddUniqueScene(List<Scene> scenes, Scene scene) {
            for (int i = 0; i < scenes.Count; i++) {
                if (scenes[i] == scene) {
                    return;
                }
            }

            scenes.Add(scene);
        }

        #endregion

        #region Transition Management

        private bool TryBeginTransition(string operation) {
            if (isTransitioning) {
                CustomLogger.LogWarning(
                    true,
                    $"SceneLoader: Cannot execute '{operation}'. Another transition is already running."
                );

                return false;
            }

            isTransitioning = true;

            return true;
        }

        private void EndTransition() {
            isTransitioning = false;
        }

        #endregion

        #region Event Handlers

        private void HandleSceneLoaded(string sceneName) {
            OnSceneLoaded.Invoke(sceneName);
        }

        private void HandleSceneUnloaded(string sceneName) {
            OnSceneUnloaded.Invoke(sceneName);
        }

        private void HandleLoadCompleted() {
            OnLoadCompleted.Invoke();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores progress so consumers can poll it independently.
        /// </summary>
        private class PullProgress : IProgress<float> {
            public float Value { get; private set; }

            public void Report(float value) {
                Value = Mathf.Clamp01(value);
            }

            public void Reset() {
                Value = 0f;
            }
        }

        #endregion
    }
}