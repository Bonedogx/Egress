using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace Blackbox.Runtime.SceneSystem {
    [Serializable]
    public class SceneGroup {
        #region Public Fields

        public string groupName = "New Scene Group";

        public List<SceneData> Scenes = new();

        #endregion

        #region Public API

        /// <summary>
        /// Finds the first valid scene name matching a role.
        /// Retained for compatibility with existing callers.
        /// </summary>
        public string FindSceneNameByType(SceneType sceneType) {
            return TryGetSceneNameByType(sceneType, out string sceneName)
                ? sceneName
                : null;
        }

        /// <summary>
        /// Attempts to find a scene by its designated role.
        /// </summary>
        public bool TryGetSceneNameByType(SceneType sceneType, out string sceneName) {
            sceneName = null;

            if (Scenes == null)
                return false;

            for (int i = 0; i < Scenes.Count; i++) {
                SceneData scene = Scenes[i];

                if (scene == null ||
                    scene.sceneType != sceneType ||
                    scene.Reference == null) {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(scene.Name))
                    continue;

                sceneName = scene.Name;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Validates the group before it is loaded.
        /// Errors prevent loading. Warnings allow loading
        /// with a deterministic fallback where possible.
        /// </summary>
        public bool Validate(out List<string> errors, out List<string> warnings) {
            errors = new List<string>();
            warnings = new List<string>();

            if (Scenes == null) {
                errors.Add("Scene list is null.");
                return false;
            }

            if (Scenes.Count == 0) {
                errors.Add("Scene group contains no scenes.");
                return false;
            }

            var sceneNames = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            int activeSceneCount = 0;
            int validSceneCount = 0;

            for (int i = 0; i < Scenes.Count; i++) {
                SceneData scene = Scenes[i];

                if (scene == null) {
                    errors.Add(
                        $"Scene entry at index {i} is null."
                    );

                    continue;
                }

                if (scene.sceneType == SceneType.ActiveScene) {
                    activeSceneCount++;
                }

                if (!Enum.IsDefined(typeof(SceneType), scene.sceneType)) {
                    errors.Add(
                        $"Scene entry at index {i} has an invalid SceneType."
                    );

                    continue;
                }

                if (scene.Reference == null) {
                    errors.Add(
                        $"Scene entry at index {i} has no SceneField reference."
                    );

                    continue;
                }

                string sceneName = scene.Name;

                if (string.IsNullOrWhiteSpace(sceneName)) {
                    errors.Add(
                        $"Scene entry at index {i} has an empty scene name."
                    );

                    continue;
                }

                SceneState state = scene.Reference.SceneState;

                if (!Enum.IsDefined(typeof(SceneState), state)) {
                    errors.Add(
                        $"Scene '{sceneName}' has an invalid SceneState."
                    );

                    continue;
                }

                switch (state) {
                    case SceneState.Regular:
                        break;

                    case SceneState.Addressable:

#if !UNITY_ADDRESSABLES_EXIST
                        errors.Add(
                            $"Scene '{sceneName}' uses Addressables, but Addressables support is not enabled."
                        );
                        continue;
#endif
                        break;

                    default:
                        errors.Add(
                            $"Scene '{sceneName}' uses unsupported SceneState '{state}'."
                        );
                        continue;
                }

                if (!sceneNames.Add(sceneName)) {
                    errors.Add(
                        $"Scene '{sceneName}' appears more than once in the group. Duplicate scene names are not supported."
                    );

                    continue;
                }

                validSceneCount++;
            }

            if (validSceneCount == 0) {
                errors.Add(
                    "Scene group does not contain any valid scene entries."
                );
            }

            if (activeSceneCount > 1) {
                errors.Add(
                    "Scene group contains multiple ActiveScene entries. Only one is allowed."
                );
            }
            else if (activeSceneCount == 0) {
                warnings.Add(
                    "No ActiveScene entry is configured. The first valid scene will be used as the active scene."
                );
            }

            return errors.Count == 0;
        }

        #endregion
    }

    [Serializable]
    public class SceneData {
        #region Public Fields

        public SceneField Reference;

        public SceneType sceneType;

        #endregion

        #region Properties

        public string Name => Reference?.SceneName;

        public bool HasValidReference => Reference != null && !string.IsNullOrWhiteSpace(Reference.SceneName);

        #endregion
    }

    [PublicAPI]
    public enum SceneState {
        UnSafe = 0,
        Regular = 1,
        Addressable = 2
    }
}