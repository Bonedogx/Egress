using System;
using Blackbox.Editor.Inspector.Attributes;
using Blackbox.Runtime.Weather;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Weather {
    /// <summary>
    /// Inspector for every weather module: shows whether it is registered and running, flags a missing hub
    /// or required module, then draws the normal fields and any [Button] methods.
    /// </summary>
    [CustomEditor(typeof(WeatherModule), true)]
    [CanEditMultipleObjects]
    public class WeatherModuleEditor : UnityEditor.Editor {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI() {
            if (targets.Length == 1) DrawStatus((WeatherModule)target);

            DrawDefaultInspector();
            ButtonDrawerUtility.DrawButtons(target);
        }

        private static void DrawStatus(WeatherModule module) {
            var hub = module.GetComponentInParent<WeatherHub>(true);
            if (hub == null) {
                EditorGUILayout.HelpBox("No WeatherHub on this object or its parents, so this module will never run.", MessageType.Warning);
                return;
            }

            if (module.Hub != null) {
                EditorGUILayout.HelpBox(
                    $"Registered with '{hub.name}'. Order {module.Order}, {(module.IsActive ? "active" : "inactive")}.", MessageType.Info);
            } else {
                EditorGUILayout.HelpBox(
                    $"Not registered yet. It registers when '{hub.name}' starts (Play mode or edit-mode preview). Order {module.Order}.", MessageType.None);
            }

            WeatherModule[] siblings = hub.GetComponentsInChildren<WeatherModule>(true);
            foreach (object attribute in module.GetType().GetCustomAttributes(typeof(RequiresWeatherModuleAttribute), true)) {
                Type required = ((RequiresWeatherModuleAttribute)attribute).ModuleType;
                if (HasOther(siblings, required, module)) continue;

                EditorGUILayout.HelpBox($"Requires {required.Name} on the same hub, which is missing.", MessageType.Warning);
                if (!required.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(required) && GUILayout.Button($"Add {required.Name} To Hub"))
                    Undo.AddComponent(hub.gameObject, required);
            }
        }

        private static bool HasOther(WeatherModule[] modules, Type type, WeatherModule exclude) {
            foreach (WeatherModule module in modules)
                if (module != exclude && type.IsInstanceOfType(module)) return true;
            return false;
        }
    }
}