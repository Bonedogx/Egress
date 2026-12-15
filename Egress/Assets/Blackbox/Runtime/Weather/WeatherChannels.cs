using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Built-in channels. Defaults describe a neutral clear baseline, used to fill any weight a frame's
    /// contributions leave unclaimed. Add your own with WeatherChannel.Float/Color/Vector3.
    /// </summary>
    public static class WeatherChannels {
        // Climate
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> Temperature = WeatherChannel.Float("Temperature", 20f); // °C
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> Wetness = WeatherChannel.Float("Wetness", 0f); // 0-1
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> SnowCover = WeatherChannel.Float("SnowCover", 0f); // 0-1

        // Sky and atmosphere
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> CloudCoverage = WeatherChannel.Float("CloudCoverage", 0.2f); // 0-1
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float>
            SunIntensity = WeatherChannel.Float("SunIntensity", 1f); // multiplier
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<Color> SkyTint = WeatherChannel.Color("SkyTint", Color.white);
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> FogDensity = WeatherChannel.Float("FogDensity", 0f);
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<Color> FogColor
            = WeatherChannel.Color("FogColor", new Color(0.7f, 0.75f, 0.8f, 1f));

        // Wind
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> WindSpeed = WeatherChannel.Float("WindSpeed", 0f); // m/s
        [AutoStaticsCleanup]
        public static readonly WeatherChannel<float> WindGustiness = WeatherChannel.Float("WindGustiness", 0f); // 0-1
    }
}