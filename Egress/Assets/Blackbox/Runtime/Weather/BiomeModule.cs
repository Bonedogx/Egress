using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    public readonly struct WeightedBiome {
        public readonly WeatherBiome Biome;
        public readonly float Weight;

        public WeightedBiome(WeatherBiome biome, float weight) {
            Biome = biome;
            Weight = weight;
        }
    }

    /// <summary>The blended local adjustments other modules apply on top of the global weather.</summary>
    public readonly struct BiomeModifiers {
        public static readonly BiomeModifiers Identity = new BiomeModifiers(0f, Color.white, 1f, 0f, Color.white, 1f);

        public readonly float TemperatureOffset;
        public readonly Color SkyTint;
        public readonly float SunIntensityMultiplier;
        public readonly float FogDensityOffset;
        public readonly Color FogTint;
        public readonly float WindSpeedMultiplier;

        public BiomeModifiers(float temperatureOffset, Color skyTint, float sunIntensityMultiplier,
            float fogDensityOffset, Color fogTint, float windSpeedMultiplier) {
            TemperatureOffset = temperatureOffset;
            SkyTint = skyTint;
            SunIntensityMultiplier = sunIntensityMultiplier;
            FogDensityOffset = fogDensityOffset;
            FogTint = fogTint;
            WindSpeedMultiplier = windSpeedMultiplier;
        }
    }

    /// <summary>
    /// Works out which biomes apply at the focus point (the player or camera) and how strongly, then
    /// blends their effects. Runs first (Order -60) so every other module sees this frame's result.
    /// </summary>
    /// <remarks>
    /// Weights: biome sources report 0-1 per biome. Biomes are layered by priority - a higher priority
    /// takes what it covers first, leaving the rest to lower priorities, and whatever is left is the
    /// global biome - so the weights always total 1. Equal priorities split their share in proportion to
    /// their weights. Weights then move smoothly (Blend Seconds), so teleporting cross-fades.
    /// Effects: weather is remapped through <see cref="IWeatherProfileFilter"/>; <see cref="Modifiers"/>
    /// is read by climate, atmosphere and wind; ambience is chosen by the ambience module.
    /// </remarks>
    [AddComponentMenu("Blackbox/Weather/Modules/Biome Module")]
    public class BiomeModule : WeatherModule, IWeatherProfileFilter {
        #region Inspector
        [Title("Biomes")]
        [SerializeField, Tooltip("Applies wherever no other biome does. Empty = no adjustments.")]
        private WeatherBiome globalBiome;
        [SerializeField, Tooltip("Where biomes are measured from. Empty = the main camera.")]
        private Transform focusTarget;
        [SerializeField, Min(0f), Tooltip("Seconds for biome weights to settle. Smooths moving fast or teleporting. 0 = instant.")]
        private float blendSeconds = 1f;
        #endregion

        #region Private Fields
        private readonly Dictionary<WeatherBiome, float> raw = new();
        private readonly Dictionary<WeatherBiome, float> targets = new();
        private readonly Dictionary<WeatherBiome, float> smoothed = new();
        private readonly List<(WeatherBiome biome, float weight)> layered = new();
        private readonly List<WeatherBiome> keyBuffer = new();
        private readonly List<WeightedBiome> active = new();
        private WeatherBiome runtimeGlobal;
        private WeatherBiome effectiveGlobal;
        private Camera cachedCamera;
        private Vector3? focusOverride;
        #endregion

        #region Public State
        public override int Order => -60;

        /// <summary>Biomes with a non-zero weight, strongest first. Weights total 1. Rebuilt every frame.</summary>
        public IReadOnlyList<WeightedBiome> ActiveBiomes => active;

        public BiomeModifiers Modifiers { get; private set; } = BiomeModifiers.Identity;

        /// <summary>The position biomes were last measured at.</summary>
        public Vector3 FocusPosition { get; private set; }

        public Transform FocusTarget { get => focusTarget; set => focusTarget = value; }
        #endregion

        #region WeatherModule
        protected override void OnAttached() {
            effectiveGlobal = globalBiome;
            if (effectiveGlobal == null) {
                runtimeGlobal = ScriptableObject.CreateInstance<WeatherBiome>();
                runtimeGlobal.name = "Global (default)";
                effectiveGlobal = runtimeGlobal;
            }

            smoothed.Clear();
            smoothed[effectiveGlobal] = 1f;
            Rebuild();
        }

        protected override void OnDetached() {
            smoothed.Clear();
            targets.Clear();
            active.Clear();
            Modifiers = BiomeModifiers.Identity;

            if (runtimeGlobal != null) {
                if (Application.isPlaying) Destroy(runtimeGlobal);
                else DestroyImmediate(runtimeGlobal);
            }

            runtimeGlobal = null;
            effectiveGlobal = null;
        }

        protected override void OnUpdateWeatherWeights(WeatherFrameContext context) {
            FocusPosition = ResolveFocus();
            ComputeTargets(FocusPosition);
            Smooth(context.DeltaTime);
            Rebuild();
        }
        #endregion

        #region Public API
        /// <summary>Measures biomes from this position instead of the focus target (cutscenes, map previews).</summary>
        public void SetFocusOverride(Vector3 position) => focusOverride = position;

        public void ClearFocusOverride() => focusOverride = null;

        public float GetWeight(WeatherBiome biome) => biome != null && smoothed.TryGetValue(biome, out float w) ? w : 0f;
        #endregion

        #region IWeatherProfileFilter
        public void Filter(IReadOnlyList<WeightedProfile> input, List<WeightedProfile> output) {
            output.Clear();

            for (int b = 0; b < active.Count; b++) {
                WeatherBiome biome = active[b].Biome;
                float biomeWeight = active[b].Weight;

                for (int i = 0; i < input.Count; i++) {
                    WeatherProfile mapped = biome.Map(input[i].Profile);
                    if (mapped == null) continue;
                    Add(output, mapped, input[i].Weight * biomeWeight);
                }
            }
        }

        private static void Add(List<WeightedProfile> list, WeatherProfile profile, float weight) {
            if (!(weight > 0f)) return;

            for (int i = 0; i < list.Count; i++) {
                if (list[i].Profile != profile) continue;
                list[i] = new WeightedProfile(profile, list[i].Weight + weight);
                return;
            }

            list.Add(new WeightedProfile(profile, weight));
        }
        #endregion

        #region Weights
        private Vector3 ResolveFocus() {
            if (focusOverride.HasValue) return focusOverride.Value;
            if (focusTarget) return focusTarget.position;

            if (!cachedCamera) cachedCamera = Camera.main;
            return cachedCamera ? cachedCamera.transform.position : FocusPosition;
        }

        private void ComputeTargets(Vector3 focus) {
            // Strongest source per biome.
            raw.Clear();
            var sources = BiomeSources.All;
            for (int i = 0; i < sources.Count; i++) {
                WeatherBiome biome = sources[i].Biome;
                if (biome == null) continue;

                float weight = Mathf.Clamp01(sources[i].EvaluateWeight(focus));
                if (weight <= 0f) continue;
                raw[biome] = raw.TryGetValue(biome, out float existing) ? Mathf.Max(existing, weight) : weight;
            }

            layered.Clear();
            foreach (KeyValuePair<WeatherBiome, float> pair in raw) layered.Add((pair.Key, pair.Value));
            layered.Sort(static (a, b) => b.biome.Priority.CompareTo(a.biome.Priority));

            // Highest priority claims its coverage first; the rest falls to lower priorities, then global.
            targets.Clear();
            float remaining = 1f;
            int start = 0;
            while (start < layered.Count) {
                int priority = layered[start].biome.Priority;
                float sum = 0f, max = 0f;
                int end = start;
                while (end < layered.Count && layered[end].biome.Priority == priority) {
                    sum += layered[end].weight;
                    max = Mathf.Max(max, layered[end].weight);
                    end++;
                }

                float share = remaining * max;
                for (int i = start; i < end; i++) targets[layered[i].biome] = share * layered[i].weight / sum;
                remaining -= share;
                start = end;
            }

            targets[effectiveGlobal] = (targets.TryGetValue(effectiveGlobal, out float g) ? g : 0f) + remaining;
        }

        private void Smooth(float deltaTime) {
            foreach (WeatherBiome biome in targets.Keys)
                if (!smoothed.ContainsKey(biome)) smoothed[biome] = 0f;

            keyBuffer.Clear();
            keyBuffer.AddRange(smoothed.Keys);

            float total = 0f;
            foreach (WeatherBiome biome in keyBuffer) {
                float target = targets.TryGetValue(biome, out float t) ? t : 0f;
                float value = blendSeconds <= 0f
                    ? target
                    : Mathf.MoveTowards(smoothed[biome], target, deltaTime / blendSeconds);

                if (value <= 0f && target <= 0f) {
                    smoothed.Remove(biome);
                    continue;
                }

                smoothed[biome] = value;
                total += value;
            }

            // Moves are equal and opposite so the total stays 1; normalise to absorb rounding.
            if (total <= 0f) {
                smoothed[effectiveGlobal] = 1f;
                return;
            }

            if (Mathf.Abs(total - 1f) > 1e-4f) {
                keyBuffer.Clear();
                keyBuffer.AddRange(smoothed.Keys);
                foreach (WeatherBiome biome in keyBuffer) smoothed[biome] /= total;
            }
        }

        private void Rebuild() {
            active.Clear();
            foreach (KeyValuePair<WeatherBiome, float> pair in smoothed)
                if (pair.Value > 0f) active.Add(new WeightedBiome(pair.Key, pair.Value));
            active.Sort(static (a, b) => b.Weight.CompareTo(a.Weight));

            float temperature = 0f, sun = 0f, fog = 0f, wind = 0f;
            Color sky = new Color(0f, 0f, 0f, 0f);
            Color fogTint = new Color(0f, 0f, 0f, 0f);

            foreach (WeightedBiome entry in active) {
                float w = entry.Weight;
                WeatherBiome b = entry.Biome;
                temperature += b.TemperatureOffset * w;
                sun += b.SunIntensityMultiplier * w;
                fog += b.FogDensityOffset * w;
                wind += b.WindSpeedMultiplier * w;
                sky += b.SkyTint * w;
                fogTint += b.FogTint * w;
            }

            Modifiers = active.Count == 0
                ? BiomeModifiers.Identity
                : new BiomeModifiers(temperature, sky, sun, fog, fogTint, wind);
        }
        #endregion
    }
}