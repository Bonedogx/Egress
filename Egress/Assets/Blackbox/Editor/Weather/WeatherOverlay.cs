using Blackbox.Runtime.Weather;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.Weather {
    /// <summary>
    /// Scene view overlay: start the edit-mode preview and scrub the time of day without leaving the
    /// viewport. Hidden by default; enable it from the Scene view's Overlays menu.
    /// </summary>
    [Overlay(typeof(SceneView), OverlayId, "Weather", defaultDisplay = false)]
    public class WeatherOverlay : Overlay {
        public const string OverlayId = "Blackbox.Weather.Overlay";

        private Toggle previewToggle;
        private Slider hourSlider;
        private Label statusLabel;
        private bool dragging;

        public override VisualElement CreatePanelContent() {
            var root = new VisualElement {
                style = { minWidth = 230, paddingLeft = 6, paddingRight = 6, paddingTop = 4, paddingBottom = 4 }
            };

            root.Add(new Label("Weather") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } });

            previewToggle = new Toggle("Edit-Mode Preview");
            previewToggle.RegisterValueChangedCallback(evt => {
                if (evt.newValue) WeatherEditorSession.BeginPreview();
                else WeatherEditorSession.EndPreview();
                Refresh();
            });
            root.Add(previewToggle);

            hourSlider = new Slider("Hour", 0f, 24f) { showInputField = true };
            hourSlider.RegisterValueChangedCallback(evt => {
                WeatherHub hub = WeatherEditorSession.Hub;
                if (hub == null || !hub.TryGetModule(out TimeModule time)) return;
                time.SetTime(evt.newValue);
                WeatherEditorSession.Refresh();
            });
            hourSlider.RegisterCallback<PointerDownEvent>(_ => dragging = true, TrickleDown.TrickleDown);
            hourSlider.RegisterCallback<PointerUpEvent>(_ => dragging = false, TrickleDown.TrickleDown);
            hourSlider.RegisterCallback<PointerCaptureOutEvent>(_ => dragging = false);
            root.Add(hourSlider);

            root.Add(new Button(() => EditorWindow.GetWindow<WeatherDebugWindow>("Weather Debug")) {
                text = "Open Debug Window",
                style = { marginTop = 4 }
            });

            statusLabel = new Label { style = { marginTop = 4, unityFontStyleAndWeight = FontStyle.Italic } };
            root.Add(statusLabel);

            // Polled: the clock changes every frame and this panel only needs to feel live.
            root.schedule.Execute(Refresh).Every(200);
            Refresh();
            return root;
        }

        private void Refresh() {
            if (previewToggle == null) return;

            WeatherHub hub = WeatherEditorSession.Hub;
            bool hasHub = hub != null;
            previewToggle.SetEnabled(hasHub && !Application.isPlaying);
            previewToggle.SetValueWithoutNotify(WeatherEditorSession.IsPreviewing);

            TimeModule time = null;
            bool live = hasHub && hub.TryGetModule(out time);
            hourSlider.SetEnabled(live);

            if (live && !dragging) hourSlider.SetValueWithoutNotify(time.TimeOfDay);

            statusLabel.text = !hasHub ? "No WeatherHub in the scene"
                : !live ? "Not running (start the preview or press Play)"
                : $"{time.Hour:00}:{time.Minute:00}  {time.Phase}";
        }
    }
}