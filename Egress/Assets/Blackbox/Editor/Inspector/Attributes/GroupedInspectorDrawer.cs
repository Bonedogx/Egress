using System;
using System.Collections.Generic;
using System.Reflection;
using Blackbox.Core.Attributes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Editor.Inspector.Attributes {
    /// <summary>
    /// Draws every visible property in its normal declaration order, except fields carrying a GroupAttribute are pulled
    /// together and rendered under a shared BoxGroup/FoldoutGroup header at the position of the
    /// first field in that group.
    /// SerializeReference-backed interface/abstract class fields get an inline type-picker button
    /// (via TypeCache.GetTypesDerivedFrom) instead of Unity's native right-click "Select Type" menu.
    /// </summary>
    public static class GroupedInspectorDrawer {
        #region Layout Entry Class
        class LayoutEntry {
            public bool IsGroup;
            public string FieldName;
            public string GroupName;
            public bool IsFoldout;
            public List<string> GroupFieldNames;
        }
        #endregion

        #region Private Static Fields
        private static readonly Dictionary<Type, List<LayoutEntry>> LayoutCache = new();
        private static readonly Dictionary<(Object target, string groupName), bool> FoldoutState = new();
        #endregion
        
        #region Public API 
        /// <summary>
        /// Draws the full inspector for serializedObject, grouping fields per their GroupAttribute.
        /// Call this in place of DrawDefaultInspector().
        /// </summary>
        public static void Draw(SerializedObject serializedObject) {
            serializedObject.Update();

            List<LayoutEntry> layout = GetOrBuildLayout(serializedObject);
            foreach (LayoutEntry entry in layout) {
                if (!entry.IsGroup) {
                    SerializedProperty property = serializedObject.FindProperty(entry.FieldName);
                    if (property != null) DrawField(property);
                    continue;
                }

                DrawGroup(serializedObject, entry);
            }

            serializedObject.ApplyModifiedProperties();
        }
        #endregion
        
        #region Private API
        private static void DrawGroup(SerializedObject serializedObject, LayoutEntry group) {
            if (group.IsFoldout) {
                var stateKey = (serializedObject.targetObject, group.GroupName);
                if (!FoldoutState.TryGetValue(stateKey, out bool expanded)) expanded = true;

                expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, group.GroupName);
                FoldoutState[stateKey] = expanded;

                if (expanded) DrawGroupFields(serializedObject, group);
                EditorGUILayout.EndFoldoutHeaderGroup();
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(group.GroupName, EditorStyles.boldLabel);
            DrawGroupFields(serializedObject, group);
            EditorGUILayout.EndVertical();
        }

        private static void DrawGroupFields(SerializedObject serializedObject, LayoutEntry group) {
            EditorGUI.indentLevel++;
            foreach (string fieldName in group.GroupFieldNames) {
                SerializedProperty property = serializedObject.FindProperty(fieldName);
                if (property != null) DrawField(property);
            }
            EditorGUI.indentLevel--;
        }

        /// <summary>
        /// Draws a single field. Managed-reference (SerializeReference-backed interface/abstract
        /// class) fields get an inline type-picker button; everything else draws through the normal
        /// PropertyField path, which still respects BlackboxFieldDrawer for any attributed field.
        /// </summary>
        private static void DrawField(SerializedProperty property) {
            if (property.propertyType != SerializedPropertyType.ManagedReference) {
                EditorGUILayout.PropertyField(property, true);
                return;
            }

            const float TypeButtonWidth = 160f;
            Rect line = GUILayoutUtility.GetRect(0, EditorGUIUtility.singleLineHeight, GUILayout.ExpandWidth(true));
            var labelRect = new Rect(line.x, line.y, line.width - TypeButtonWidth - 2f, line.height);
            var buttonRect = new Rect(labelRect.xMax + 2f, line.y, TypeButtonWidth, line.height);

            EditorGUI.LabelField(labelRect, property.displayName);
            DrawTypeSelectorButton(buttonRect, property);

            if (property.managedReferenceValue == null) return;

            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(property, GUIContent.none, true);
            EditorGUI.indentLevel--;
        }

        private static void DrawTypeSelectorButton(Rect rect, SerializedProperty property) {
            if (GUI.Button(rect, GetCurrentTypeName(property), EditorStyles.popup)) ShowTypeMenu(property);
        }

        private static string GetCurrentTypeName(SerializedProperty property) {
            string fullTypename = property.managedReferenceFullTypename;
            if (string.IsNullOrEmpty(fullTypename)) return "None";

            int spaceIndex = fullTypename.IndexOf(' ');
            string typeName = spaceIndex >= 0 ? fullTypename[(spaceIndex + 1)..] : fullTypename;
            int lastDot = typeName.LastIndexOf('.');
            return lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
        }

        private static void ShowTypeMenu(SerializedProperty property) {
            Type fieldType = GetManagedReferenceFieldType(property);
            if (fieldType == null) return;

            var menu = new GenericMenu();
            bool isCurrentlyNone = string.IsNullOrEmpty(property.managedReferenceFullTypename);
            menu.AddItem(new GUIContent("None"), isCurrentlyNone, () => AssignType(property, null));

            foreach (Type candidate in TypeCache.GetTypesDerivedFrom(fieldType)) {
                if (candidate.IsAbstract || candidate.IsGenericTypeDefinition) continue;
                if (candidate.GetConstructor(Type.EmptyTypes) == null) continue;

                Type capturedType = candidate;
                menu.AddItem(new GUIContent(candidate.Name), IsCurrentType(property, candidate), () => AssignType(property, capturedType));
            }

            menu.ShowAsContext();
        }

        private static bool IsCurrentType(SerializedProperty property, Type type) {
            string fullTypename = property.managedReferenceFullTypename;
            if (string.IsNullOrEmpty(fullTypename)) return false;

            int spaceIndex = fullTypename.IndexOf(' ');
            string typeName = spaceIndex >= 0 ? fullTypename[(spaceIndex + 1)..] : fullTypename;
            return typeName == type.FullName;
        }

        private static void AssignType(SerializedProperty property, Type type) {
            property.serializedObject.Update();
            property.managedReferenceValue = type == null ? null : Activator.CreateInstance(type);
            property.serializedObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// Resolves the field's declared interface/abstract type directly from the SerializedProperty
        /// (rather than via FieldInfo), so this also works for managed-reference elements nested
        /// inside collections, not just top-level fields.
        /// </summary>
        private static Type GetManagedReferenceFieldType(SerializedProperty property) {
            string fieldTypename = property.managedReferenceFieldTypename;
            if (string.IsNullOrEmpty(fieldTypename)) return null;

            int spaceIndex = fieldTypename.IndexOf(' ');
            if (spaceIndex < 0) return null;

            string assemblyName = fieldTypename[..spaceIndex];
            string typeName = fieldTypename[(spaceIndex + 1)..];

            foreach (Assembly assembly in UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()) {
                if (assembly.GetName().Name != assemblyName) continue;
                return assembly.GetType(typeName);
            }

            return null;
        }

        private static List<LayoutEntry> GetOrBuildLayout(SerializedObject serializedObject) {
            Type type = serializedObject.targetObject.GetType();
            if (LayoutCache.TryGetValue(type, out List<LayoutEntry> cached)) return cached;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var entries = new List<LayoutEntry>();
            var groupIndexByName = new Dictionary<string, int>();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren)) {
                enterChildren = false;
                if (iterator.name == "m_Script") continue;

                FieldInfo fieldInfo = type.GetField(iterator.name, flags);
                GroupAttribute group = fieldInfo?.GetCustomAttribute<GroupAttribute>();

                if (group == null) {
                    entries.Add(new LayoutEntry { IsGroup = false, FieldName = iterator.name });
                    continue;
                }

                if (!groupIndexByName.TryGetValue(group.GroupName, out int index)) {
                    index = entries.Count;
                    entries.Add(new LayoutEntry {
                        IsGroup = true,
                        GroupName = group.GroupName,
                        IsFoldout = group is FoldoutGroupAttribute,
                        GroupFieldNames = new List<string>()
                    });
                    groupIndexByName[group.GroupName] = index;
                }

                entries[groupIndexByName[group.GroupName]].GroupFieldNames.Add(iterator.name);
            }

            LayoutCache[type] = entries;
            return entries;
        }
        #endregion
    }
}