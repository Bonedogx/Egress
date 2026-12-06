using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Verification helper. Optionally contributes a profile at a chosen weight, and logs the clock, the
    /// resolved channels, and (if present) climate, weather and wind state. Safe to delete later.
    /// </summary>
    [AddComponentMenu("Blackbox/Weather/Debug/Variable Probe")]
    public class WeatherVariableProbe : WeatherModule {
        [SerializeField, Tooltip("Optional. Contributed every frame at the weight below.")]
        private WeatherProfile profile;
        [SerializeField, Range(0f, 1f)] private float weight = 1f;
        [SerializeField, Min(0.1f)] private float logIntervalSeconds = 2f;

        private float nextLogTime;

        protected override void OnUpdateWeatherWeights(WeatherFrameContext context) {
            if (profile) profile.ContributeTo(Hub.Variables, weight);
        }

        protected override void OnPropagateVariables(WeatherFrameContext context) {
            if (Time.unscaledTime < nextLogTime) return;
            nextLogTime = Time.unscaledTime + logIntervalSeconds;

            WeatherVariableStore v = Hub.Variables;
            string clock = Hub.TryGetModule(out TimeModule time)
                ? $"{time.Hour:00}:{time.Minute:00} day {time.Day} ({time.Phase})"
                : "no TimeModule";

            string weather = "";
            if (Hub.TryGetModule(out WeatherProfileModule profiles)) {
                string current = profiles.CurrentProfile ? profiles.CurrentProfile.name : "none";
                weather = $" weather={current}{(profiles.IsTransitioning ? $" ({profiles.TransitionProgress:P0})" : "")}";
            }

            string climate = Hub.TryGetModule(out ClimateModule c)
                ? $" feelsLike={c.Temperature:F1}C wet={c.Wetness:F2} snow={c.SnowCover:F2}"
                : "";

            string wind = Hub.TryGetModule(out WindModule w)
                ? $" wind={w.Speed:F1}m/s (base {w.BaseSpeed:F1}) dir={w.Direction}"
                : "";

            string biomeText = "";
            if (Hub.TryGetModule(out BiomeModule biomes)) {
                biomeText = " biomes=";
                foreach (WeightedBiome entry in biomes.ActiveBiomes) biomeText += $"{entry.Biome.name}:{entry.Weight:F2} ";
            }

            CustomLogger.Log(true,
                $"[{clock}]{weather} temp={v.Get(WeatherChannels.Temperature):F1} clouds={v.Get(WeatherChannels.CloudCoverage):F2} " +
                $"fog={v.Get(WeatherChannels.FogDensity):F2}{climate}{wind}{biomeText}");
        }
    }
}