using System;
using Blackbox.Runtime.Weather;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Weather {
    /// <summary>Hub inspector: setup checks before you press Play, and live module status while running.</summary>
    [CustomEditor(typeof(WeatherHub))]
    public class WeatherHubEditor : UnityEditor.Editor {
        private bool showModules = true;

        public override bool RequiresConstantRepaint() => Application.isPlaying || ((WeatherHub)target).IsPreviewing;

        public override void OnInspectorGUI() {
            DrawDefaultInspector();

            var hub = (WeatherHub)target;
            EditorGUILayout.Space();

            DrawModules(hub);
            DrawSetupWarnings(hub);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Open Debug Window")) {
                    WeatherEditorSession.SetHub(hub);
                    EditorWindow.GetWindow<WeatherDebugWindow>("Weather Debug");
                }

                using (new EditorGUI.DisabledScope(hub.Modules.Count == 0)) {
                    if (GUILayout.Button("Tick Once")) hub.Tick(Time.deltaTime);
                }
            }
        }

        private void DrawModules(WeatherHub hub) {
            bool running = hub.Modules.Count > 0;
            WeatherModule[] found = hub.GetComponentsInChildren<WeatherModule>(true);

            showModules = EditorGUILayout.Foldout(showModules,
                running ? $"Modules ({hub.Modules.Count} registered, frame {hub.FrameIndex})" : $"Modules ({found.Length} found, not running)", true);
            if (!showModules) return;

            EditorGUI.indentLevel++;
            if (running) {
                foreach (IWeatherModule module in hub.Modules) {
                    EditorGUILayout.LabelField($"{module.GetType().Name}", $"Order {module.Order}, {(module.IsActive ? "active" : "inactive")}");
                }
            } else {
                Array.Sort(found, static (a, b) => a.Order.CompareTo(b.Order));
                foreach (WeatherModule module in found) EditorGUILayout.LabelField(module.GetType().Name, $"Order {module.Order}");
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawSetupWarnings(WeatherHub hub) {
            WeatherModule[] modules = hub.GetComponentsInChildren<WeatherModule>(true);
            if (modules.Length == 0) {
                EditorGUILayout.HelpBox("No weather modules found on this object or its children. Add TimeModule, WeatherProfileModule and others here.", MessageType.Warning);
                return;
            }

            foreach (WeatherModule module in modules) {
                Type type = module.GetType();

                foreach (object attribute in type.GetCustomAttributes(typeof(RequiresWeatherModuleAttribute), true)) {
                    Type required = ((RequiresWeatherModuleAttribute)attribute).ModuleType;
                    if (Provides(modules, required, module)) continue;

                    EditorGUILayout.HelpBox($"{type.Name} requires {required.Name}, which is missing. The hub will reject it.", MessageType.Warning);
                    if (!required.IsAbstract && typeof(MonoBehaviour).IsAssignableFrom(required) && GUILayout.Button($"Add {required.Name}"))
                        Undo.AddComponent(hub.gameObject, required);
                }

                foreach (object attribute in type.GetCustomAttributes(typeof(ConflictsWithWeatherModuleAttribute), true)) {
                    Type conflict = ((ConflictsWithWeatherModuleAttribute)attribute).ModuleType;
                    if (Provides(modules, conflict, module))
                        EditorGUILayout.HelpBox($"{type.Name} conflicts with {conflict.Name}. The hub will reject {type.Name}.", MessageType.Error);
                }
            }

            for (int i = 0; i < modules.Length; i++) {
                for (int j = i + 1; j < modules.Length; j++) {
                    if (modules[i].GetType() != modules[j].GetType()) continue;
                    EditorGUILayout.HelpBox($"Two {modules[i].GetType().Name} modules. Lookups return only the first.", MessageType.Warning);
                }
            }
        }

        private static bool Provides(WeatherModule[] modules, Type type, WeatherModule exclude) {
            foreach (WeatherModule module in modules)
                if (module != exclude && type.IsInstanceOfType(module)) return true;
            return false;
        }
    }
}