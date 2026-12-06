using Blackbox.Core.Attributes;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Ambient sound beds driven by the state of the world: daylight, wind, wetness, snow, cloud cover and
    /// time of day. Each layer's volume is its base volume times the curve of every driver it has. Runs
    /// at Order 30.
    /// </summary>
    /// <remarks>
    /// Source values are read in UpdateFXWeights, before this frame's atmosphere, climate and wind modules
    /// run, so they are one frame old. That is stable and order-independent, and inaudible for ambience.
    /// </remarks>
    [RequiresWeatherModule(typeof(TimeModule))]
    [AddComponentMenu("Blackbox/Weather/Modules/Ambience Module")]
    public class AmbienceModule : WeatherModule {
        #region Inspector
        [Title("Ambience")]
        [SerializeField] private AmbienceProfile profile;
        [SerializeField, Min(0f), Tooltip("Seconds for a layer to fade fully in or out.")]
        private float fadeSeconds = 3f;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField] private AudioMixerGroup mixerGroup;
        [SerializeField, Min(0.1f), Tooltip("Wind speed (m/s) that counts as 1 for the WindSpeed source.")]
        private float windSpeedReference = 15f;
        #endregion

        #region Private Fields
        private TimeModule time;
        private Transform root;
        private AudioFXRunner audio;
        private float daylight;
        private float windSpeed01;
        private float wetness;
        private float snowCover;
        private float cloudCoverage;
        private float timeOfDay01;
        #endregion

        #region Public State
        public override int Order => 30;
        public AmbienceProfile Profile => profile;
        public float MasterVolume { get => masterVolume; set => masterVolume = Mathf.Clamp01(value); }
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            time = Hub.GetModule<TimeModule>();
            if (!Application.isPlaying) return; // edit-mode preview stays silent

            root = new GameObject("Ambience").transform;
            root.SetParent(transform, false);
            audio = new AudioFXRunner(root);
        }

        protected override void OnDetached() {
            audio?.Dispose();
            audio = null;

            if (root != null) {
                if (Application.isPlaying) Object.Destroy(root.gameObject);
                else Object.DestroyImmediate(root.gameObject);
            }

            root = null;
            time = null;
        }

        protected override void OnUpdateFXWeights(WeatherFrameContext context) {
            if (audio == null) return;
            audio.BeginFrame();
            ReadSources();

            // Each active biome plays its own ambience (or the default profile) at its blend weight.
            if (Hub.TryGetModule(out BiomeModule biomes)) {
                var active = biomes.ActiveBiomes;
                for (int i = 0; i < active.Count; i++) {
                    AmbienceProfile biomeProfile = active[i].Biome.Ambience != null ? active[i].Biome.Ambience : profile;
                    AccumulateProfile(biomeProfile, active[i].Weight);
                }
            } else {
                AccumulateProfile(profile, 1f);
            }
        }

        private void AccumulateProfile(AmbienceProfile source, float scale) {
            if (source == null || !(scale > 0f)) return;

            var layers = source.Layers;
            for (int i = 0; i < layers.Count; i++) {
                AmbienceLayer layer = layers[i];
                if (layer == null || layer.Clip == null) continue;

                float volume = layer.Volume;
                for (int d = 0; d < layer.Drivers.Count && volume > 0f; d++) {
                    AmbienceDriver driver = layer.Drivers[d];
                    if (driver?.Curve == null) continue;
                    volume *= Mathf.Clamp01(driver.Curve.Evaluate(ValueOf(driver.Source)));
                }

                audio.Accumulate(layer.Clip, volume * scale);
            }
        }

        protected override void OnPropagateVariables(WeatherFrameContext context) =>
            audio?.Apply(context.DeltaTime, fadeSeconds, masterVolume, mixerGroup);
        #endregion

        #region Public API
        /// <summary>Swaps the ambience set (for example when entering a biome). Layers cross-fade.</summary>
        public void SetProfile(AmbienceProfile newProfile) => profile = newProfile;
        #endregion

        #region Private API
        private void ReadSources() {
            WeatherVariableStore variables = Hub.Variables;

            if (Hub.TryGetModule(out AtmosphereModule atmosphere)) {
                daylight = atmosphere.DaylightFactor;
            } else {
                daylight = time.Phase == DayPhase.Day ? 1f : time.Phase == DayPhase.Night ? 0f : 0.5f;
            }

            float windSpeed = Hub.TryGetModule(out WindModule wind) ? wind.Speed : variables.Get(WeatherChannels.WindSpeed);
            windSpeed01 = Mathf.Clamp01(windSpeed / windSpeedReference);

            if (Hub.TryGetModule(out ClimateModule climate)) {
                wetness = climate.Wetness;
                snowCover = climate.SnowCover;
            } else {
                wetness = variables.Get(WeatherChannels.Wetness);
                snowCover = variables.Get(WeatherChannels.SnowCover);
            }

            cloudCoverage = Mathf.Clamp01(variables.Get(WeatherChannels.CloudCoverage));
            timeOfDay01 = time.NormalizedTimeOfDay;
        }

        private float ValueOf(AmbienceSource source) {
            switch (source) {
                case AmbienceSource.Daylight: return daylight;
                case AmbienceSource.Night: return 1f - daylight;
                case AmbienceSource.WindSpeed: return windSpeed01;
                case AmbienceSource.Wetness: return wetness;
                case AmbienceSource.SnowCover: return snowCover;
                case AmbienceSource.CloudCoverage: return cloudCoverage;
                case AmbienceSource.TimeOfDay: return timeOfDay01;
                default: return 0f;
            }
        }
        #endregion
    }
}