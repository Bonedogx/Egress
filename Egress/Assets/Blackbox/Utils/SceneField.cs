using Blackbox.SceneSystem;
using UnityEditor;
using UnityEngine;
#if UNITY_ADDRESSABLES_EXIST
using UnityEngine.AddressableAssets;
#endif
namespace Blackbox.Utils {
    /// <summary>
    /// Allows for safe, drag and drop scene references in the Unity Inspector.
    /// Automatically updates its internal string name if the scene asset is renamed or moved. 
    /// </summary>
    [System.Serializable]
    public class SceneField {
        [SerializeField] private Object m_SceneAsset;

        [SerializeField] private string m_SceneName = "";

        [SerializeField] private SceneState m_SceneState = SceneState.Regular;
        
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

#if UNITY_EDITOR
    [CustomPropertyDrawer(typeof(SceneField))]
    public class SceneFieldPropertyDrawer : PropertyDrawer {
        public override void OnGUI(Rect _position, SerializedProperty _property, GUIContent _label) {
            EditorGUI.BeginProperty(_position, GUIContent.none, _property);
            SerializedProperty sceneAsset = _property.FindPropertyRelative("m_SceneAsset");
            SerializedProperty sceneName = _property.FindPropertyRelative("m_SceneName");
            _position = EditorGUI.PrefixLabel(_position, GUIUtility.GetControlID(FocusType.Passive), _label);
            if (sceneAsset != null) {
                sceneAsset.objectReferenceValue
                    = EditorGUI.ObjectField(_position, sceneAsset.objectReferenceValue, typeof(SceneAsset), false);

                if (sceneAsset.objectReferenceValue != null) {
                    sceneName.stringValue = (sceneAsset.objectReferenceValue as SceneAsset).name;
                }
            }

            EditorGUI.EndProperty();
        }
    }
#endif
}