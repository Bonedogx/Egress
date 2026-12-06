using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Verification helper: logs each phase for the first few frames so you can confirm the order.
    /// Safe to delete once real modules exist.
    /// </summary>
    [AddComponentMenu("Blackbox/Weather/Debug/Pipeline Probe")]
    public class WeatherPipelineProbe : WeatherModule {
        [SerializeField, Min(1)] private int framesToLog = 1;

        protected override void OnAttached() =>
            CustomLogger.Log(true, $"Probe attached. Hub has {Hub.Modules.Count} module(s).");

        protected override void OnFrameReset(WeatherFrameContext context) => Log(WeatherPhase.FrameReset, context);
        protected override void OnUpdateWeatherWeights(WeatherFrameContext context) => Log(WeatherPhase.UpdateWeatherWeights, context);
        protected override void OnUpdateFXWeights(WeatherFrameContext context) => Log(WeatherPhase.UpdateFXWeights, context);
        protected override void OnPropagateVariables(WeatherFrameContext context) => Log(WeatherPhase.PropagateVariables, context);
        protected override void OnPostUpdate(WeatherFrameContext context) => Log(WeatherPhase.PostUpdate, context);

        private void Log(WeatherPhase phase, WeatherFrameContext context) {
            if (context.FrameIndex > framesToLog) return;
            CustomLogger.Log(true, $"Frame {context.FrameIndex}: {phase}");
        }
    }
}