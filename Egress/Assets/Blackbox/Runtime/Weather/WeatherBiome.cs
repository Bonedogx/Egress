using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>Under this biome, <see cref="From"/> weather is shown as <see cref="To"/> (null = no weather).</summary>
    [Serializable]
    public class WeatherRemap {
        public WeatherProfile From;
        [Tooltip("Leave empty for no weather at all (the default look shows).")]
        public WeatherProfile To;
    }

    /// <summary>
    /// A region's local character: which weather it really shows, and how it shifts temperature, light,
    /// fog, wind and ambient sound. Placed in the world with BiomeVolume / BiomePoint and blended by
    /// BiomeModule. Effects are neutral by default, so a biome only changes what you set.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherBiome", menuName = "Blackbox/Weather/Weather Biome")]
    public class WeatherBiome : ScriptableObject {
        #region Inspector
        [Title("Priority")]
        [SerializeField, Tooltip("When biomes overlap, higher priority takes precedence. Equal priorities share the overlap.")]
        private int priority;

        [Title("Weather")]
        [SerializeField, Tooltip("If set, every weather is shown as this profile here (explicit remaps below win).")]
        private WeatherProfile replaceAllWith;
        [SerializeField] private List<WeatherRemap> remaps = new();

        [Title("Climate")]
        [SerializeField, Tooltip("Added to the temperature in °C.")]
        private float temperatureOffset;

        [Title("Atmosphere")]
        [SerializeField] private Color skyTint = Color.white;
        [SerializeField, Min(0f), Tooltip("Multiplier on sunlight, e.g. 0 for a cave.")]
        private float sunIntensityMultiplier = 1f;
        [SerializeField, Tooltip("Added to the 0-1 fog density channel before it is scaled.")]
        private float fogDensityOffset;
        [SerializeField] private Color fogTint = Color.white;

        [Title("Wind")]
        [SerializeField, Min(0f)] private float windSpeedMultiplier = 1f;

        [Title("Ambience")]
        [SerializeField, Tooltip("Ambient sounds here. Empty = the AmbienceModule's own profile.")]
        private AmbienceProfile ambience;
        #endregion

        #region Public Properties
        public int Priority => priority;
        public float TemperatureOffset => temperatureOffset;
        public Color SkyTint => skyTint;
        public float SunIntensityMultiplier => sunIntensityMultiplier;
        public float FogDensityOffset => fogDensityOffset;
        public Color FogTint => fogTint;
        public float WindSpeedMultiplier => windSpeedMultiplier;
        public AmbienceProfile Ambience => ambience;
        #endregion

        #region Public API
        /// <summary>The profile this biome shows in place of <paramref name="source"/>. May be null (no weather).</summary>
        public WeatherProfile Map(WeatherProfile source) {
            foreach (WeatherRemap remap in remaps)
                if (remap != null && remap.From == source) return remap.To;

            return replaceAllWith != null ? replaceAllWith : source;
        }
        #endregion
    }
}