using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// One kind of weather (Clear, Overcast, Storm, Snow...) described as target values for the shared
    /// channels. The WeatherModule (M3) fades profiles in and out; each profile contributes its values to
    /// the variable store scaled by its current weight. FX (particles, audio) arrive in M4.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherProfile", menuName = "Blackbox/Weather/Weather Profile")]
    public class WeatherProfile : ScriptableObject {
        #region Inspector
        [Title("Climate")]
        [SerializeField, Range(-50f, 60f), Tooltip("Air temperature in °C.")]
        private float temperature = 20f;
        [SerializeField, Range(0f, 1f), Tooltip("How wet surfaces become under this weather.")]
        private float wetness;
        [SerializeField, Range(0f, 1f), Tooltip("How much snow cover this weather builds towards.")]
        private float snowCover;

        [Title("Sky")]
        [SerializeField, Range(0f, 1f)] private float cloudCoverage = 0.2f;
        [SerializeField, Range(0f, 2f), Tooltip("Multiplier on sun light intensity.")]
        private float sunIntensity = 1f;
        [SerializeField] private Color skyTint = Color.white;
        [SerializeField, Range(0f, 1f)] private float fogDensity;
        [SerializeField] private Color fogColor = new Color(0.7f, 0.75f, 0.8f, 1f);

        [Title("Wind")]
        [SerializeField, Range(0f, 50f), Tooltip("Wind speed in m/s.")]
        private float windSpeed;
        [SerializeField, Range(0f, 1f)] private float windGustiness;

        [Title("FX")]
        [SerializeField, Tooltip("Particles, screen effects and audio that fade in with this weather. Optional.")]
        private WeatherFXProfile fxProfile;

        [Title("Transition")]
        [SerializeField, Min(0f), Tooltip("Seconds this profile takes to fade in or out.")]
        private float transitionSeconds = 20f;
        #endregion

        #region Public Properties
        public float Temperature => temperature;
        public float Wetness => wetness;
        public float SnowCover => snowCover;
        public float CloudCoverage => cloudCoverage;
        public float SunIntensity => sunIntensity;
        public Color SkyTint => skyTint;
        public float FogDensity => fogDensity;
        public Color FogColor => fogColor;
        public float WindSpeed => windSpeed;
        public float WindGustiness => windGustiness;
        public float TransitionSeconds => transitionSeconds;
        public WeatherFXProfile FX => fxProfile;
        #endregion

        #region Public API
        /// <summary>Contributes every channel value of this profile at the given weight.</summary>
        public void ContributeTo(WeatherVariableStore store, float weight) {
            store.Contribute(WeatherChannels.Temperature, temperature, weight);
            store.Contribute(WeatherChannels.Wetness, wetness, weight);
            store.Contribute(WeatherChannels.SnowCover, snowCover, weight);
            store.Contribute(WeatherChannels.CloudCoverage, cloudCoverage, weight);
            store.Contribute(WeatherChannels.SunIntensity, sunIntensity, weight);
            store.Contribute(WeatherChannels.SkyTint, skyTint, weight);
            store.Contribute(WeatherChannels.FogDensity, fogDensity, weight);
            store.Contribute(WeatherChannels.FogColor, fogColor, weight);
            store.Contribute(WeatherChannels.WindSpeed, windSpeed, weight);
            store.Contribute(WeatherChannels.WindGustiness, windGustiness, weight);
        }
        #endregion
    }
}