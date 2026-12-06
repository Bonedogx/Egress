using System;
using Blackbox.Runtime.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Editor.Weather {
    /// <summary>
    /// Shared state for the weather editor tools: which hub is being inspected, and the edit-mode preview
    /// (registering the hub's modules outside Play mode and ticking them from the editor loop). The
    /// debug window, scene overlay and inspectors all go through this, so they stay in sync.
    /// </summary>
    [InitializeOnLoad]
    public static class WeatherEditorSession {
        private static WeatherHub hub;
        private static WeatherPreviewSnapshot snapshot;
        private static bool previewActive;
        private static bool focusOnSceneView;
        private static double lastTickTime;
        private static double nextSearchTime;

        /// <summary>How much faster than real time the preview runs (a 600 s day at 60x passes in 10 s).</summary>
        public static float PreviewSpeed { get; set; } = 60f;
        public static bool PreviewPaused { get; set; }

        static WeatherEditorSession() {
            EditorApplication.update += OnUpdate;
            EditorApplication.playModeStateChanged += static state => {
                if (state == PlayModeStateChange.ExitingEditMode) EndPreview();
            };
            AssemblyReloadEvents.beforeAssemblyReload += EndPreview;
            EditorSceneManager.sceneSaving += static (scene, path) => EndPreview();
            EditorSceneManager.sceneClosing += static (scene, removing) => EndPreview();
            EditorSceneManager.sceneOpening += static (path, mode) => EndPreview();
        }

        #region Public State
        /// <summary>The hub the tools act on. Found automatically in the open scene unless set.</summary>
        public static WeatherHub Hub {
            get {
                if (hub == null && EditorApplication.timeSinceStartup >= nextSearchTime) {
                    nextSearchTime = EditorApplication.timeSinceStartup + 0.5;
                    hub = Object.FindFirstObjectByType<WeatherHub>();
                }

                return hub;
            }
        }

        public static bool IsPreviewing => previewActive && hub != null && hub.IsPreviewing;

        /// <summary>Measure biomes from the Scene view camera instead of the hub's focus target.</summary>
        public static bool FocusOnSceneView {
            get => focusOnSceneView;
            set {
                focusOnSceneView = value;
                if (!value && hub != null && hub.TryGetModule(out BiomeModule biomes)) biomes.ClearFocusOverride();
            }
        }
        #endregion

        #region Public API
        public static void SetHub(WeatherHub target) {
            if (hub == target) return;
            EndPreview();
            hub = target;
        }

        /// <summary>Starts driving the hub from the editor outside Play mode. Returns false if it cannot.</summary>
        public static bool BeginPreview() {
            WeatherHub target = Hub;
            if (target == null || Application.isPlaying || previewActive) return false;

            snapshot = WeatherPreviewSnapshot.Capture();
            target.BeginPreview();
            previewActive = true;
            lastTickTime = EditorApplication.timeSinceStartup;
            Refresh();
            return true;
        }

        /// <summary>Stops the preview and puts the scene's lighting back.</summary>
        public static void EndPreview() {
            if (!previewActive) return;
            previewActive = false;

            if (hub != null) hub.EndPreview();
            snapshot?.Restore();
            snapshot = null;
            SceneView.RepaintAll();
        }

        /// <summary>
        /// Re-applies the current state without advancing time. Call after changing the clock or weather while
        /// the preview (or the game) is paused so the change shows immediately.
        /// </summary>
        public static void Refresh() {
            if (hub == null || hub.Modules.Count == 0) return;
            if (IsPreviewing || hub.IsPaused) hub.Tick(0f);
            SceneView.RepaintAll();
        }
        #endregion

        #region Editor Loop
        private static void OnUpdate() {
            WeatherHub target = hub;
            if (previewActive && target == null) {
                EndPreview(); // the hub was deleted mid-preview; still restore the lighting
                return;
            }

            if (target == null) return;
            if (focusOnSceneView) ApplyFocus(target);
            if (!previewActive) return;

            double now = EditorApplication.timeSinceStartup;
            float deltaTime = (float)Math.Min(now - lastTickTime, 0.1); // ignore editor stalls
            lastTickTime = now;
            if (PreviewPaused) return;

            target.Tick(deltaTime * PreviewSpeed);
            SceneView.RepaintAll();
        }

        private static void ApplyFocus(WeatherHub target) {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null || !target.TryGetModule(out BiomeModule biomes)) return;
            biomes.SetFocusOverride(view.camera.transform.position);
        }
        #endregion
    }
}