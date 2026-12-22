#if UNITY_EDITOR
using Blackbox.Runtime.SceneSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Editor.Inspector.SceneSystem {
    [CustomPropertyDrawer(typeof(SceneField))]
    public class SceneFieldPropertyDrawer : PropertyDrawer {
        #region GUI

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            SerializedProperty sceneAsset =
                property.FindPropertyRelative("sceneAsset");

            SerializedProperty sceneName =
                property.FindPropertyRelative("sceneName");

            if (sceneAsset == null || sceneName == null) {
                EditorGUI.LabelField(
                    position,
                    label.text,
                    "Invalid SceneField data."
                );

                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            position = EditorGUI.PrefixLabel(position, label);

            EditorGUI.BeginChangeCheck();

            Object selectedScene = EditorGUI.ObjectField(
                position,
                sceneAsset.objectReferenceValue,
                typeof(SceneAsset),
                false
            );

            if (EditorGUI.EndChangeCheck()) {
                sceneAsset.objectReferenceValue = selectedScene;

                SceneAsset selectedAsset = selectedScene as SceneAsset;

                sceneName.stringValue = selectedAsset != null
                    ? selectedAsset.name
                    : string.Empty;
            }

            // Keep the cached name synchronized with the asset.
            SceneAsset currentAsset =
                sceneAsset.objectReferenceValue as SceneAsset;

            string expectedName = currentAsset != null
                ? currentAsset.name
                : string.Empty;

            if (sceneName.stringValue != expectedName) {
                sceneName.stringValue = expectedName;
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            return EditorGUIUtility.singleLineHeight;
        }

        #endregion
    }
}
#endif
