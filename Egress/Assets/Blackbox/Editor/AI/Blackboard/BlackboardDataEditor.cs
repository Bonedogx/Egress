using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Blackbox.Editor.AI.Blackboard {
    [CustomEditor(typeof(BlackboardData))]
    public class BlackboardDataEditor : UnityEditor.Editor {
        private ReorderableList entryList;

        private void OnEnable() {
            SerializedProperty entriesProperty = serializedObject.FindProperty("entries");

            entryList = new ReorderableList(
                serializedObject,
                entriesProperty,
                true,
                true,
                true,
                true);

            entryList.drawHeaderCallback = rect => {
                float keyWidth = rect.width * 0.3f;

                EditorGUI.LabelField(new Rect(rect.x, rect.y, keyWidth, EditorGUIUtility.singleLineHeight), "Key");

                EditorGUI.LabelField(new Rect(
                    rect.x + keyWidth + 5f, rect.y, rect.width - keyWidth - 5f,
                    EditorGUIUtility.singleLineHeight), "Value");
            };

            entryList.drawElementCallback =
                (rect, index, isActive, isFocused) => {
                    SerializedProperty element =
                        entryList.serializedProperty
                            .GetArrayElementAtIndex(index);

                    rect.y += 2f;

                    SerializedProperty keyName =
                        element.FindPropertyRelative("keyName");

                    SerializedProperty value =
                        element.FindPropertyRelative("value");

                    SerializedProperty valueType =
                        element.FindPropertyRelative("valueType");

                    if (keyName == null || value == null)
                        return;

                    float keyWidth = rect.width * 0.3f;

                    Rect keyRect = new(
                        rect.x,
                        rect.y,
                        keyWidth,
                        EditorGUIUtility.singleLineHeight);

                    Rect valueRect = new(
                        rect.x + keyWidth + 5f,
                        rect.y,
                        rect.width - keyWidth - 5f,
                        EditorGUIUtility.singleLineHeight);

                    // Draw the key name.
                    EditorGUI.PropertyField(
                        keyRect,
                        keyName,
                        GUIContent.none);

                    // AnyValuePropertyDrawer handles type and value.
                    EditorGUI.PropertyField(
                        valueRect,
                        value,
                        GUIContent.none);

                    // Keep the legacy serialized type synchronized.
                    // BlackboardEntryData.OnAfterDeserialize uses this
                    // field to restore AnyValue.type.
                    if (valueType != null) {
                        SerializedProperty innerType =
                            value.FindPropertyRelative("type");

                        if (innerType != null) {
                            valueType.enumValueIndex =
                                innerType.enumValueIndex;
                        }
                    }
                };
        }

        public override void OnInspectorGUI() {
            serializedObject.Update();

            entryList.DoLayoutList();

            serializedObject.ApplyModifiedProperties();
        }
    }
}