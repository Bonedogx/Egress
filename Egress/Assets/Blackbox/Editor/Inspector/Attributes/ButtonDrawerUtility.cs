using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.Attributes {
    public static class ButtonDrawerUtility {
        #region Static Fields
        private static readonly Dictionary<Type, MethodInfo[]> MethodCache = new();
        #endregion
        
        #region Public API | [DrawButtons]
        /// <summary>
        /// Draws a button for every [Button]-attributed parameterless method on the target's type.
        /// Call this after the default inspector has been drawn.
        /// </summary>
        /// <param name="target">The inspected object.</param>
        [HideInCallstack]
        public static void DrawButtons(UnityEngine.Object target) {
            if (target == null) return;

            Type type = target.GetType();
            if (!MethodCache.TryGetValue(type, out MethodInfo[] methods)) {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static |
                                           BindingFlags.Public | BindingFlags.NonPublic;

                methods = type.GetMethods(flags)
                    .Where(m => m.GetCustomAttribute<ButtonAttribute>() != null)
                    .ToArray();

                MethodCache[type] = methods;
            }

            if (methods.Length == 0) return;

            EditorGUILayout.Space();

            foreach (MethodInfo method in methods) {
                if (method.GetParameters().Length > 0) {
                    CustomLogger.LogWarning(true,
                        $"[Button] on {type.Name}.{method.Name} is ignored - only parameterless methods are supported.");
                    continue;
                }

                var buttonAttribute = method.GetCustomAttribute<ButtonAttribute>();
                string label = string.IsNullOrEmpty(buttonAttribute.Label)
                    ? ObjectNames.NicifyVariableName(method.Name)
                    : buttonAttribute.Label;

                if (!GUILayout.Button(label)) continue;

                object instance = method.IsStatic ? null : target;
                Undo.RecordObject(target, $"Invoke {label}");
                method.Invoke(instance, null);
                EditorUtility.SetDirty(target);
            }
        }
        #endregion
    }
}