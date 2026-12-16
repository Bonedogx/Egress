using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.AI.Blackboard {
    [CustomPropertyDrawer(typeof(AnyValue))]
    public sealed class AnyValuePropertyDrawer : PropertyDrawer {
        private const float TypeFieldWidth = 100f;
        private const float FieldSpacing = 4f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            try {
                SerializedProperty typeProperty =
                    property.FindPropertyRelative("type");

                if (typeProperty == null) {
                    EditorGUI.LabelField(position, "Invalid AnyValue property.");

                    return;
                }

                // Respect the normal property label and indentation.
                Rect contentRect = EditorGUI.PrefixLabel(position, label);

                // Calculate the type dropdown and value field.
                float typeWidth = Mathf.Min(TypeFieldWidth, contentRect.width * 0.4f);

                Rect typeRect = new(contentRect.x, contentRect.y, typeWidth, EditorGUIUtility.singleLineHeight);

                Rect valueRect = new(contentRect.x + typeWidth + FieldSpacing, contentRect.y, 
                    contentRect.width - typeWidth - FieldSpacing, EditorGUIUtility.singleLineHeight);

                // Draw the value type dropdown.
                EditorGUI.PropertyField(typeRect, typeProperty, GUIContent.none);

                // Find the serialized value field for the selected type.
                string valueFieldName = GetValueFieldName(typeProperty.enumValueIndex);

                if (string.IsNullOrEmpty(valueFieldName)) {
                    EditorGUI.LabelField(valueRect, "Unsupported value type.");

                    return;
                }

                SerializedProperty valueProperty = property.FindPropertyRelative(valueFieldName);

                if (valueProperty == null) {
                    EditorGUI.LabelField(valueRect, "Value field not found.");

                    return;
                }

                // Draw only the field belonging to the selected type.
                EditorGUI.PropertyField(valueRect, valueProperty, GUIContent.none);
            }
            finally {
                EditorGUI.EndProperty();
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            return EditorGUIUtility.singleLineHeight;
        }

        private static string GetValueFieldName(int typeIndex) {
            return typeIndex switch {
                (int)AnyValue.ValueType.Int => "intValue",
                (int)AnyValue.ValueType.Float => "floatValue",
                (int)AnyValue.ValueType.Bool => "boolValue",
                (int)AnyValue.ValueType.String => "stringValue",
                (int)AnyValue.ValueType.Vector3 => "vector3Value",
                _ => null
            };
        }
    }
}