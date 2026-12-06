using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.Attributes {
    /// <summary>
    /// Unity only invokes ONE PropertyDrawer per field, even when several PropertyAttributes with
    /// registered drawers are stacked on it. Registering this single class against every Blackbox
    /// field-level attribute (ReadOnly, ShowIf/HideIf, LabelText, Required) sidesteps that limit:
    /// whichever attribute Unity happens to resolve, this drawer reads fieldInfo directly and
    /// composes the effects of every Blackbox attribute actually present on the member.
    /// Title/InfoBox are intentionally NOT registered here - they're DecoratorDrawers, which Unity
    /// does let stack freely, so they don't need this workaround.
    /// </summary>
    [CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
    [CustomPropertyDrawer(typeof(ConditionalDisplayAttribute), true)]
    [CustomPropertyDrawer(typeof(LabelTextAttribute))]
    [CustomPropertyDrawer(typeof(RequiredAttribute))]
    public class BlackboxFieldDrawer : PropertyDrawer {
        #region Fields
        private static readonly Dictionary<(Type type, string member), MemberInfo> ConditionMemberCache = new();
        #endregion
        
        #region Public API
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            if (!ShouldShow(property)) return 0f;

            float height = EditorGUI.GetPropertyHeight(property, ResolveLabel(label), true);
            if (TryGetRequired(out RequiredAttribute required) && IsEmpty(property)) height += RequiredWarningHeight;
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            if (!ShouldShow(property)) return;

            GUIContent resolvedLabel = ResolveLabel(label);
            bool readOnly = HasAttribute<ReadOnlyAttribute>();
            bool isRequiredAndEmpty = TryGetRequired(out RequiredAttribute required) && IsEmpty(property);

            Rect fieldRect = position;
            if (isRequiredAndEmpty) fieldRect.height = position.height - RequiredWarningHeight;

            using (new EditorGUI.DisabledScope(readOnly)) {
                EditorGUI.PropertyField(fieldRect, property, resolvedLabel, true);
            }

            if (isRequiredAndEmpty) {
                var warningRect = new Rect(position.x, fieldRect.yMax + 2f, position.width, RequiredWarningHeight - 2f);
                string message = string.IsNullOrEmpty(required.Message) ? $"{resolvedLabel.text} is required." : required.Message;
                EditorGUI.HelpBox(warningRect, message, MessageType.Warning);
            }
        }
        #endregion
        
        #region Private API
        private GUIContent ResolveLabel(GUIContent label) {
            var labelText = fieldInfo.GetCustomAttribute<LabelTextAttribute>();
            return labelText != null ? new GUIContent(labelText.Label, label.tooltip) : label;
        }

        private bool TryGetRequired(out RequiredAttribute required) {
            required = fieldInfo.GetCustomAttribute<RequiredAttribute>();
            return required != null;
        }

        private bool HasAttribute<T>() where T : Attribute => fieldInfo.GetCustomAttribute<T>() != null;

        private static float RequiredWarningHeight => EditorGUIUtility.singleLineHeight * 1.6f + 4f;

        private static bool IsEmpty(SerializedProperty property) => property.propertyType switch {
            SerializedPropertyType.ObjectReference => property.objectReferenceValue == null,
            SerializedPropertyType.String => string.IsNullOrEmpty(property.stringValue),
            SerializedPropertyType.ExposedReference => property.exposedReferenceValue == null,
            _ => false
        };

        private bool ShouldShow(SerializedProperty property) {
            ConditionalDisplayAttribute[] conditionals = fieldInfo.GetCustomAttributes<ConditionalDisplayAttribute>().ToArray();
            if (conditionals.Length == 0) return true;

            object target = property.serializedObject.targetObject;
            Type type = target.GetType();

            return conditionals.All(conditional => EvaluateCondition(target, type, conditional));
        }

        private static bool EvaluateCondition(object target, Type type, ConditionalDisplayAttribute conditional) {
            var key = (type, conditional.ConditionMember);
            if (!ConditionMemberCache.TryGetValue(key, out MemberInfo member)) {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                member = (MemberInfo)type.GetField(conditional.ConditionMember, flags)
                    ?? (MemberInfo)type.GetProperty(conditional.ConditionMember, flags)
                    ?? type.GetMethod(conditional.ConditionMember, flags);
                ConditionMemberCache[key] = member;

                if (member == null) {
                    CustomLogger.LogWarning(true,
                        $"[{conditional.GetType().Name}] on {type.Name} could not resolve member '{conditional.ConditionMember}' - field will always show.");
                }
            }

            if (member == null) return true; // Fail open so a typo doesn't silently swallow a field.

            object value = member switch {
                FieldInfo f => f.GetValue(target),
                PropertyInfo p => p.GetValue(target),
                MethodInfo m => m.Invoke(target, null),
                _ => null
            };

            bool conditionMet = conditional.HasCompareValue ? Equals(value, conditional.CompareValue) : value is true;
            return conditional is HideIfAttribute ? !conditionMet : conditionMet;
        }
        #endregion
    }
}