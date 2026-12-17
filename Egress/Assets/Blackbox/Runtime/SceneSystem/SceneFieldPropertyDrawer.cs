using Blackbox.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.SceneSystem {
    [CustomPropertyDrawer(typeof(SceneField))]
    public class SceneFieldPropertyDrawer : PropertyDrawer {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            SerializedProperty sceneAsset = property.FindPropertyRelative("m_SceneAsset");
            SerializedProperty sceneName = property.FindPropertyRelative("m_SceneName");

            if (sceneAsset == null || sceneName == null) {
                EditorGUI.LabelField(position, label.text, "Invalid SceneField data.");
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            position = EditorGUI.PrefixLabel(position, label);

            EditorGUI.BeginChangeCheck();

            Object selectedScene 
                = EditorGUI.ObjectField(position, sceneAsset.objectReferenceValue, typeof(SceneAsset), false);

            if (EditorGUI.EndChangeCheck()) {
                sceneAsset.objectReferenceValue = selectedScene;
            }

            // Refresh the serialized scene name when the
            // referenced scene asset is renamed.
            SceneAsset asset = sceneAsset.objectReferenceValue as SceneAsset;

            string expectedName = asset != null ? asset.name : string.Empty;

            if (sceneName.stringValue != expectedName) {
                sceneName.stringValue = expectedName;
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(
            SerializedProperty property,
            GUIContent label) {
            return EditorGUIUtility.singleLineHeight;
        }
    }
}