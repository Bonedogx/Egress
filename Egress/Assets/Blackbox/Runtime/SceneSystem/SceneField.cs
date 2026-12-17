using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.SceneSystem {
    /// <summary>
    /// Allows for safe, drag and drop scene references in the Unity Inspector.
    /// Automatically updates its internal string name if the scene asset is renamed or moved. 
    /// </summary>
    [Serializable]
    public class SceneField {
        #region Inspector Fields
        [SerializeField] private Object m_SceneAsset;
        [SerializeField] private string m_SceneName = "";
        [SerializeField] private SceneState m_SceneState = SceneState.Regular;
        #endregion
        
         #if UNITY_ADDRESSABLES_EXIST
        [SerializeField] private AssetReferenceScene m_SceneReference;
        [SerializeField] private bool m_UseAddressables;
        #endif

        public string SceneName {
            get { return m_SceneName; }
        }

        public SceneState SceneState {
            get { return m_SceneState; }
        }
        
        public string GetPathOrAddress() {
        #if UNITY_ADDRESSABLES_EXIST
            if (m_UseAddressables && m_SceneReference != null) {
                return m_SceneReference.RuntimeKey.ToString();
            }
        #endif
            return m_SceneAsset != null ? m_SceneAsset.name : string.Empty;
        }

        /// <summary>
        /// Returns the project-relative asset path of the referenced scene (e.g. "Assets/Scenes/Bootstrap.unity").
        /// Editor-only: intended for use with EditorSceneManager / AssetDatabase APIs, not at runtime.
        /// </summary>
        public string GetScenePath() {
        #if UNITY_EDITOR
            return m_SceneAsset != null ? AssetDatabase.GetAssetPath(m_SceneAsset) : string.Empty;
        #else
            return string.Empty;
        #endif
        }

        public static implicit operator string(SceneField sceneField) {
            return sceneField.SceneName;
        }
    }
}