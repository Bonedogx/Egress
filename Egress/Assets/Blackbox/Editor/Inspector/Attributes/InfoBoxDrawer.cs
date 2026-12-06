using Blackbox.Core.Attributes;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.Attributes {
    [CustomPropertyDrawer(typeof(InfoBoxAttribute))]
    public class InfoBoxDrawer : DecoratorDrawer {
        #region Private Static Fields
        private const float Spacing = 2f;
        #endregion
        
        #region Public API 
        public override float GetHeight() {
            var infoBox = (InfoBoxAttribute)attribute;
            float contentHeight = EditorStyles.helpBox.CalcHeight(new GUIContent(infoBox.Message), EditorGUIUtility.currentViewWidth - 20f);
            return Mathf.Max(contentHeight, EditorGUIUtility.singleLineHeight * 2f) + Spacing * 2f;
        }

        public override void OnGUI(Rect position) {
            var infoBox = (InfoBoxAttribute)attribute;
            var rect = new Rect(position.x, position.y + Spacing, position.width, position.height - Spacing * 2f);
            EditorGUI.HelpBox(rect, infoBox.Message, ToMessageType(infoBox.Type));
        }
        #endregion
        
        #region Private API
        private static MessageType ToMessageType(InfoBoxType type) => type switch {
            InfoBoxType.Warning => MessageType.Warning,
            InfoBoxType.Error => MessageType.Error,
            _ => MessageType.Info
        };
        #endregion
    }
}