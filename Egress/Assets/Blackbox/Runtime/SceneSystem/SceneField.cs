using System;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Blackbox.Runtime.SceneSystem {
    /// <summary>
    /// Stores a reference to a scene asset.
    /// </summary>
    [Serializable]
    public class SceneField {
        #region Inspector Fields

        [FormerlySerializedAs("m_SceneAsset")]
        [SerializeField] private Object sceneAsset;

        [FormerlySerializedAs("m_SceneName")]
        [SerializeField] private string sceneName = "";

        #endregion

        #region Properties

        public string SceneName => sceneName;

        #endregion

        #region Public API

        /// <summary>
        /// Returns the project-relative asset path of the referenced scene.
        /// Intended for editor-only scene operations.
        /// </summary>
        public string GetScenePath() {
#if UNITY_EDITOR
            return sceneAsset != null
                ? AssetDatabase.GetAssetPath(sceneAsset)
                : string.Empty;
#else
            return string.Empty;
#endif
        }

        public static implicit operator string(SceneField sceneField) {
            return sceneField?.SceneName ?? string.Empty;
        }

        #endregion
    }
}