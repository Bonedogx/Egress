using System;
using System.Collections.Generic;
using Blackbox.Runtime.Weather;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Weather {
    /// <summary>
    /// Live view and control panel for a WeatherHub. Works in Play mode and in the edit-mode preview:
    /// scrub the clock, force weather, watch biome weights, and read every resolved value.
    /// </summary>
    public sealed class WeatherDebugWindow : EditorWindow {
        private const string MenuPath = "Tools/Blackbox/Weather/Debug Window";

        private Vector2 scroll;
        private WeatherProfile[] profiles = Array.Empty<WeatherProfile>();
        private string[] profileNames = Array.Empty<string>();
        private int selectedProfile;
        private float transitionSeconds = 5f;
        private bool showClock = true, showWeather = true, showBiomes = true, showWorld = true;
        private bool showChannels, showModules;

        [MenuItem(MenuPath)]
        private static void Open() {
            var window = GetWindow<WeatherDebugWindow>("Weather Debug");
            window.minSize = new Vector2(340f, 420f);
        }

        private void OnEnable() => RefreshProfiles();

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI() {
            WeatherHub hub = DrawHubField();
            if (hub == null) {
                EditorGUILayout.HelpBox("No WeatherHub in the open scene. Add one, or assign it above.", MessageType.Info);
                return;
            }

            DrawModeBar(hub);
            if (hub.Modules.Count == 0) {
                EditorGUILayout.HelpBox("The hub isn't running. Enter Play mode or start the edit-mode preview.", MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawClock(hub);
            DrawWeather(hub);
            DrawBiomes(hub);
            DrawWorld(hub);
            DrawChannels(hub);
            DrawModules(hub);
            EditorGUILayout.EndScrollView();
        }

        #region Header
        private static WeatherHub DrawHubField() {
            EditorGUI.BeginChangeCheck();
            var chosen = (WeatherHub)EditorGUILayout.ObjectField("Weather Hub", WeatherEditorSession.Hub, typeof(WeatherHub), true);
            if (EditorGUI.EndChangeCheck()) WeatherEditorSession.SetHub(chosen);
            return WeatherEditorSession.Hub;
        }

        private static void DrawModeBar(WeatherHub hub) {
            if (Application.isPlaying) {
                hub.IsPaused = EditorGUILayout.Toggle("Pause Weather", hub.IsPaused);
                return;
            }

            if (!WeatherEditorSession.IsPreviewing) {
                if (GUILayout.Button("Start Edit-Mode Preview")) WeatherEditorSession.BeginPreview();
                EditorGUILayout.HelpBox(
                    "Preview drives scene lighting, skybox and fog from the editor. It stops and restores them before you save, enter Play mode or reload scripts. Particles and audio stay off.",
                    MessageType.None);
                return;
            }

            if (GUILayout.Button("Stop Preview")) {
                WeatherEditorSession.EndPreview();
                return;
            }

            WeatherEditorSession.PreviewSpeed = EditorGUILayout.Slider("Preview Speed", WeatherEditorSession.PreviewSpeed, 1f, 600f);
            WeatherEditorSession.PreviewPaused = EditorGUILayout.Toggle("Pause Preview", WeatherEditorSession.PreviewPaused);
        }
        #endregion

        #region Sections
        private void DrawClock(WeatherHub hub) {
            showClock = EditorGUILayout.Foldout(showClock, "Clock", true);
            if (!showClock) return;
            if (!hub.TryGetModule(out TimeModule time)) {
                EditorGUILayout.HelpBox("No TimeModule.", MessageType.Warning);
                return;
            }

            EditorGUI.indentLevel++;

            EditorGUI.BeginChangeCheck();
            float hour = EditorGUILayout.Slider("Time of Day", time.TimeOfDay, 0f, 24f);
            if (EditorGUI.EndChangeCheck()) {
                time.SetTime(hour);
                WeatherEditorSession.Refresh();
            }

            EditorGUI.BeginChangeCheck();
            int day = EditorGUILayout.IntField("Day", time.Day);
            if (EditorGUI.EndChangeCheck()) {
                time.SetDay(day);
                WeatherEditorSession.Refresh();
            }

            using (new EditorGUILayout.HorizontalScope()) {
                if (GUILayout.Button("Dawn")) JumpTo(time, time.SunriseHour);
                if (GUILayout.Button("Noon")) JumpTo(time, (time.SunriseHour + time.SunsetHour) * 0.5f);
                if (GUILayout.Button("Dusk")) JumpTo(time, time.SunsetHour);
                if (GUILayout.Button("Midnight")) JumpTo(time, 0f);
            }

            time.IsRunning = EditorGUILayout.Toggle("Clock Running", time.IsRunning);
            time.TimeScale = EditorGUILayout.Slider("Time Scale", time.TimeScale, 0f, 60f);
            time.DayLengthSeconds = EditorGUILayout.FloatField("Day Length (s)", time.DayLengthSeconds);

            EditorGUILayout.LabelField("Clock", $"{time.Hour:00}:{time.Minute:00}  ({time.Phase})");
            EditorGUILayout.LabelField("Calendar", $"Day {time.DayOfYear + 1} of {time.DaysPerYear}, year {time.Year + 1}");

            EditorGUI.indentLevel--;
        }

        private void DrawWeather(WeatherHub hub) {
            showWeather = EditorGUILayout.Foldout(showWeather, "Weather", true);
            if (!showWeather) return;
            if (!hub.TryGetModule(out WeatherProfileModule weather)) {
                EditorGUILayout.HelpBox("No WeatherProfileModule.", MessageType.Warning);
                return;
            }

            EditorGUI.indentLevel++;

            EditorGUILayout.LabelField("Current", weather.CurrentProfile ? weather.CurrentProfile.name : "None (default look)");
            Rect bar = EditorGUILayout.GetControlRect();
            EditorGUI.ProgressBar(bar, weather.TransitionProgress, weather.IsTransitioning ? "Transitioning" : "Settled");

            if (hub.TryGetModule(out TimeModule time)) {
                double remaining = weather.NextChangeHours - time.TotalHours;
                EditorGUILayout.LabelField("Next Scheduled Change", $"in {Math.Max(0.0, remaining):F1} game hours");
            }

            if (profileNames.Length == 0) {
                EditorGUILayout.HelpBox("No WeatherProfile assets found in the project.", MessageType.None);
            } else {
                selectedProfile = Mathf.Clamp(selectedProfile, 0, profileNames.Length - 1);
                selectedProfile = EditorGUILayout.Popup("Profile", selectedProfile, profileNames);
                transitionSeconds = EditorGUILayout.FloatField(
                    new GUIContent("Transition Seconds", "-1 uses the profile's own time, 0 snaps. In preview, seconds pass at preview speed."),
                    transitionSeconds);
            }

            using (new EditorGUILayout.HorizontalScope()) {
                using (new EditorGUI.DisabledScope(profiles.Length == 0)) {
                    if (GUILayout.Button("Set Weather")) {
                        weather.SetWeather(profiles[selectedProfile], transitionSeconds);
                        WeatherEditorSession.Refresh();
                    }
                }

                if (GUILayout.Button("Clear Weather")) {
                    weather.ClearWeather(transitionSeconds);
                    WeatherEditorSession.Refresh();
                }

                if (GUILayout.Button("Refresh List", GUILayout.Width(90f))) RefreshProfiles();
            }

            EditorGUILayout.LabelField("Active Weights", EditorStyles.miniBoldLabel);
            foreach (WeightedProfile entry in weather.ActiveProfiles) Bar(entry.Profile.name, entry.Weight);

            if (weather.EffectiveProfiles.Count > 0 && hub.TryGetModule(out BiomeModule _)) {
                EditorGUILayout.LabelField("After Biome Remapping", EditorStyles.miniBoldLabel);
                foreach (WeightedProfile entry in weather.EffectiveProfiles) Bar(entry.Profile.name, entry.Weight);
            }

            EditorGUI.indentLevel--;
        }

        private void DrawBiomes(WeatherHub hub) {
            showBiomes = EditorGUILayout.Foldout(showBiomes, "Biomes", true);
            if (!showBiomes) return;
            if (!hub.TryGetModule(out BiomeModule biomes)) {
                EditorGUILayout.HelpBox("No BiomeModule.", MessageType.None);
                return;
            }

            EditorGUI.indentLevel++;
            WeatherEditorSession.FocusOnSceneView = EditorGUILayout.Toggle("Focus On Scene View", WeatherEditorSession.FocusOnSceneView);
            EditorGUILayout.LabelField("Focus Position", biomes.FocusPosition.ToString("F1"));
            foreach (WeightedBiome entry in biomes.ActiveBiomes) Bar(entry.Biome.name, entry.Weight);
            EditorGUI.indentLevel--;
        }

        private void DrawWorld(WeatherHub hub) {
            showWorld = EditorGUILayout.Foldout(showWorld, "World State", true);
            if (!showWorld) return;

            EditorGUI.indentLevel++;

            if (hub.TryGetModule(out AtmosphereModule atmosphere)) {
                EditorGUILayout.LabelField("Sun Elevation", atmosphere.SunElevation.ToString("F2"));
                Bar("Daylight", atmosphere.DaylightFactor);
                Bar("Overcast", atmosphere.Overcast);
                Bar("Moon Visibility", atmosphere.MoonVisibility);
            }

            if (hub.TryGetModule(out ClimateModule climate)) {
                EditorGUILayout.LabelField("Temperature", $"{climate.Temperature:F1} °C{(climate.IsFreezing ? "  (freezing)" : "")}");
                Bar("Wetness", climate.Wetness);
                Bar("Snow Cover", climate.SnowCover);
            }

            if (hub.TryGetModule(out WindModule wind)) {
                EditorGUILayout.LabelField("Wind", $"{wind.Speed:F1} m/s (base {wind.BaseSpeed:F1}, gust {wind.GustFactor:P0})");
                EditorGUILayout.LabelField("Wind Direction", wind.Direction.ToString("F2"));
            }

            EditorGUI.indentLevel--;
        }

        private void DrawChannels(WeatherHub hub) {
            showChannels = EditorGUILayout.Foldout(showChannels, "Resolved Channels", true);
            if (!showChannels) return;

            WeatherVariableStore v = hub.Variables;
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("Temperature", v.Get(WeatherChannels.Temperature).ToString("F1"));
            EditorGUILayout.LabelField("Wetness", v.Get(WeatherChannels.Wetness).ToString("F2"));
            EditorGUILayout.LabelField("Snow Cover", v.Get(WeatherChannels.SnowCover).ToString("F2"));
            EditorGUILayout.LabelField("Cloud Coverage", v.Get(WeatherChannels.CloudCoverage).ToString("F2"));
            EditorGUILayout.LabelField("Sun Intensity", v.Get(WeatherChannels.SunIntensity).ToString("F2"));
            EditorGUILayout.LabelField("Fog Density", v.Get(WeatherChannels.FogDensity).ToString("F3"));
            EditorGUILayout.LabelField("Wind Speed", v.Get(WeatherChannels.WindSpeed).ToString("F1"));
            EditorGUILayout.LabelField("Wind Gustiness", v.Get(WeatherChannels.WindGustiness).ToString("F2"));

            using (new EditorGUI.DisabledScope(true)) {
                EditorGUILayout.ColorField(new GUIContent("Sky Tint"), v.Get(WeatherChannels.SkyTint), false, false, false);
                EditorGUILayout.ColorField(new GUIContent("Fog Color"), v.Get(WeatherChannels.FogColor), false, false, false);
            }

            EditorGUI.indentLevel--;
        }

        private void DrawModules(WeatherHub hub) {
            showModules = EditorGUILayout.Foldout(showModules, $"Modules ({hub.Modules.Count})", true);
            if (!showModules) return;

            EditorGUI.indentLevel++;
            foreach (IWeatherModule module in hub.Modules) {
                string label = $"{module.GetType().Name}  (Order {module.Order})";
                if (module is WeatherModule behaviour) {
                    bool enabled = EditorGUILayout.ToggleLeft(label, behaviour.enabled);
                    if (enabled != behaviour.enabled) behaviour.enabled = enabled;
                } else {
                    EditorGUILayout.LabelField(label, module.IsActive ? "active" : "inactive");
                }
            }

            EditorGUI.indentLevel--;
        }
        #endregion

        #region Helpers
        private static void JumpTo(TimeModule time, float hour) {
            time.SetTime(hour);
            WeatherEditorSession.Refresh();
        }

        private static void Bar(string label, float value) {
            Rect rect = EditorGUILayout.GetControlRect();
            EditorGUI.ProgressBar(rect, Mathf.Clamp01(value), $"{label}   {value:P0}");
        }

        private void RefreshProfiles() {
            var found = new List<WeatherProfile>();
            foreach (string guid in AssetDatabase.FindAssets("t:WeatherProfile")) {
                var profile = AssetDatabase.LoadAssetAtPath<WeatherProfile>(AssetDatabase.GUIDToAssetPath(guid));
                if (profile != null) found.Add(profile);
            }

            found.Sort(static (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            profiles = found.ToArray();
            profileNames = new string[profiles.Length];
            for (int i = 0; i < profiles.Length; i++) profileNames[i] = profiles[i].name;
        }
        #endregion
    }
}