using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Turns the blended weather targets into what the world actually feels like: effective temperature
    /// (weather + season + time of day) and surface wetness / snow that build up and fade over game time.
    /// Note the Wetness and SnowCover channels are what the weather is building TOWARDS; the values here
    /// are the accumulated result. Runs in PropagateVariables at Order -10, so later modules (wind,
    /// atmosphere) can read it in the same frame.
    /// </summary>
    [RequiresWeatherModule(typeof(TimeModule))]
    [AddComponentMenu("Blackbox/Weather/Modules/Climate Module")]
    public class ClimateModule : WeatherModule {
        #region Inspector
        [Title("Temperature")]
        [SerializeField, Min(0f), Tooltip("°C swing between the coldest and warmest point of the year, per side.")]
        private float seasonalAmplitude = 12f;
        [SerializeField, Tooltip("Year progress 0-1 mapped to -1..1. Default: coldest at new year, warmest mid-year.")]
        private AnimationCurve seasonCurve = new AnimationCurve(
            new Keyframe(0f, -1f, 0f, 0f), new Keyframe(0.5f, 1f, 0f, 0f), new Keyframe(1f, -1f, 0f, 0f));
        [SerializeField, Min(0f), Tooltip("°C swing between the coldest and warmest hour of the day, per side.")]
        private float dailySwing = 5f;
        [SerializeField, Range(0f, 24f)] private float warmestHour = 15f;
        [SerializeField, Tooltip("At or below this °C snow can build and does not melt.")]
        private float freezingPoint;

        [Title("Surface (per game hour)")]
        [SerializeField, Min(0f)] private float wetnessRisePerHour = 1.5f;
        [SerializeField, Min(0f)] private float dryingPerHour = 0.3f;
        [SerializeField, Min(0f)] private float snowBuildPerHour = 0.3f;
        [SerializeField, Min(0f), Tooltip("Snow lost per hour for each °C above freezing.")]
        private float snowMeltPerHourPerDegree = 0.05f;
        #endregion

        #region Private Fields
        private TimeModule time;
        #endregion

        #region Public State
        public override int Order => -10;

        /// <summary>Weather temperature plus seasonal and daily offsets, in °C.</summary>
        public float Temperature { get; private set; }
        public bool IsFreezing => Temperature <= freezingPoint;

        /// <summary>Accumulated surface wetness, 0-1.</summary>
        public float Wetness { get; private set; }

        /// <summary>Accumulated snow cover, 0-1.</summary>
        public float SnowCover { get; private set; }
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            time = Hub.GetModule<TimeModule>();
            Temperature = Hub.Variables.Get(WeatherChannels.Temperature);
            Wetness = 0f;
            SnowCover = 0f;
        }

        protected override void OnDetached() => time = null;

        protected override void OnPropagateVariables(WeatherFrameContext context) {
            WeatherVariableStore variables = Hub.Variables;

            float season = seasonCurve.Evaluate(time.YearProgress) * seasonalAmplitude;
            float daily = Mathf.Cos((time.TimeOfDay - warmestHour) / 24f * Mathf.PI * 2f) * dailySwing;
            float biomeOffset = Hub.TryGetModule(out BiomeModule biomes) ? biomes.Modifiers.TemperatureOffset : 0f;
            Temperature = variables.Get(WeatherChannels.Temperature) + season + daily + biomeOffset;

            float hours = time.HoursAdvanced;
            UpdateWetness(variables.Get(WeatherChannels.Wetness), hours);
            UpdateSnow(variables.Get(WeatherChannels.SnowCover), hours);
        }
        #endregion

        #region Public API
        /// <summary>Sets the accumulated surface state directly (save/load, cutscenes).</summary>
        public void SetSurface(float wetness, float snowCover) {
            Wetness = Mathf.Clamp01(wetness);
            SnowCover = Mathf.Clamp01(snowCover);
        }
        #endregion

        #region Private API
        private void UpdateWetness(float target, float hours) {
            Wetness = target > Wetness
                ? Mathf.Min(target, Wetness + wetnessRisePerHour * hours)
                : Mathf.Max(target, Wetness - dryingPerHour * hours);
        }

        private void UpdateSnow(float target, float hours) {
            if (IsFreezing) {
                if (target > SnowCover) SnowCover = Mathf.Min(target, SnowCover + snowBuildPerHour * hours);
                return; // cold ground keeps its snow
            }

            if (SnowCover <= 0f) return;
            float melt = snowMeltPerHourPerDegree * (Temperature - freezingPoint) * hours;
            SnowCover = Mathf.Max(0f, SnowCover - melt);
        }
        #endregion
    }
}