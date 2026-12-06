using Blackbox.Core.Attributes;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.Attributes {
    [CustomPropertyDrawer(typeof(TitleAttribute))]
    public class TitleDrawer : DecoratorDrawer {
        #region Private Static Fields
        private const float LineHeight = 2f;
        private const float Spacing = 4f;
        #endregion
        
        #region Public APi
        public override float GetHeight() {
            var titleAttribute = (TitleAttribute)attribute;
            float height = EditorGUIUtility.singleLineHeight;
            if (!string.IsNullOrEmpty(titleAttribute.Subtitle)) height += EditorGUIUtility.singleLineHeight * 0.8f;
            return height + LineHeight + Spacing * 2f;
        }

        public override void OnGUI(Rect position) {
            var titleAttribute = (TitleAttribute)attribute;
            float y = position.y + Spacing;

            var titleRect = new Rect(position.x, y, position.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.LabelField(titleRect, titleAttribute.Title, EditorStyles.boldLabel);
            y += EditorGUIUtility.singleLineHeight;

            if (!string.IsNullOrEmpty(titleAttribute.Subtitle)) {
                float subtitleHeight = EditorGUIUtility.singleLineHeight * 0.8f;
                var subtitleRect = new Rect(position.x, y, position.width, subtitleHeight);
                EditorGUI.LabelField(subtitleRect, titleAttribute.Subtitle, EditorStyles.miniLabel);
                y += subtitleHeight;
            }

            var lineRect = new Rect(position.x, y, position.width, LineHeight);
            EditorGUI.DrawRect(lineRect, new Color(0.5f, 0.5f, 0.5f, 0.5f));
        }
        #endregion
    }
}