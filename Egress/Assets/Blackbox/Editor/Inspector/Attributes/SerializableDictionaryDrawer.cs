using System;
using Blackbox.Core.Serialization;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.Attributes {
    /// <summary>
    /// Draws SerializableDictionary&lt;TKey,TValue&gt; as an expandable foldout of key/value rows
    /// with add/remove controls and duplicate-key highlighting, instead of Unity's default
    /// two-flat-lists rendering. Registered against the open generic type definition, which Unity
    /// has supported for CustomPropertyDrawer since 2020.1.
    /// Note: attribute-based drawers (BlackboxFieldDrawer) take priority over this type-based one -
    /// stacking [ReadOnly]/[LabelText] on a dictionary field falls back to Unity's default rendering.
    /// </summary>
    [CustomPropertyDrawer(typeof(SerializableDictionary<,>))]
    [Obsolete("Obsolete")]
    public class SerializableDictionaryDrawer : PropertyDrawer {
        #region Private Static Fields
        private const float RowSpacing = 2f;
        private const float RemoveButtonWidth = 24f;
        #endregion
        
        #region Public API
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            if (!property.isExpanded) return EditorGUIUtility.singleLineHeight;

            SerializedProperty keys = property.FindPropertyRelative("keys");
            float height = EditorGUIUtility.singleLineHeight; // Foldout header.

            for (int i = 0; i < keys.arraySize; i++) height += RowHeight(property, i) + RowSpacing;
            height += EditorGUIUtility.singleLineHeight + RowSpacing; // Add-entry button.

            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            SerializedProperty keys = property.FindPropertyRelative("keys");
            SerializedProperty values = property.FindPropertyRelative("values");

            var headerRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(headerRect, property.isExpanded, $"{label.text} [{keys.arraySize}]", true);
            if (!property.isExpanded) return;

            float y = headerRect.yMax + RowSpacing;
            EditorGUI.indentLevel++;

            int removeIndex = -1;
            for (int i = 0; i < keys.arraySize; i++) {
                float rowHeight = RowHeight(property, i);
                if (DrawRow(position, y, keys, values, i, rowHeight)) removeIndex = i;
                y += rowHeight + RowSpacing;
            }

            var addRect = new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight);
            bool addClicked = GUI.Button(addRect, "Add Entry");

            EditorGUI.indentLevel--;

            // Deferred so we never mutate the arrays mid-iteration in the same OnGUI pass.
            if (removeIndex >= 0) {
                keys.DeleteArrayElementAtIndex(removeIndex);
                values.DeleteArrayElementAtIndex(removeIndex);
            }

            if (addClicked) {
                keys.arraySize++;
                values.arraySize++;
            }
        }
        #endregion
        
        #region Private API
        private float RowHeight(SerializedProperty property, int index) {
            SerializedProperty keys = property.FindPropertyRelative("keys");
            SerializedProperty values = property.FindPropertyRelative("values");
            float keyHeight = EditorGUI.GetPropertyHeight(keys.GetArrayElementAtIndex(index));
            float valueHeight = EditorGUI.GetPropertyHeight(values.GetArrayElementAtIndex(index));
            return Mathf.Max(keyHeight, valueHeight);
        }

        private static bool DrawRow(Rect position, float y, SerializedProperty keys, SerializedProperty values, int index, float rowHeight) {
            SerializedProperty keyProp = keys.GetArrayElementAtIndex(index);
            SerializedProperty valueProp = values.GetArrayElementAtIndex(index);
            bool duplicate = IsDuplicateKey(keys, index);

            float fieldWidth = (position.width - RemoveButtonWidth - 4f) * 0.5f;
            var keyRect = new Rect(position.x, y, fieldWidth, rowHeight);
            var valueRect = new Rect(keyRect.xMax + 4f, y, fieldWidth, rowHeight);
            var removeRect = new Rect(valueRect.xMax + 4f, y, RemoveButtonWidth, EditorGUIUtility.singleLineHeight);

            Color previousColor = GUI.color;
            if (duplicate) GUI.color = new Color(1f, 0.5f, 0.5f);
            EditorGUI.PropertyField(keyRect, keyProp, GUIContent.none, true);
            GUI.color = previousColor;

            EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none, true);
            return GUI.Button(removeRect, "-");
        }

        private static bool IsDuplicateKey(SerializedProperty keys, int index) {
            SerializedProperty current = keys.GetArrayElementAtIndex(index);
            for (int i = 0; i < keys.arraySize; i++) {
                if (i == index) continue;
                if (SerializedProperty.DataEquals(current, keys.GetArrayElementAtIndex(i))) return true;
            }
            return false;
        }
        #endregion
    }
}