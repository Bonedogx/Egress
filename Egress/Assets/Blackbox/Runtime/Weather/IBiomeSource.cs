using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>Anything that can say how strongly a biome applies at a position.</summary>
    public interface IBiomeSource {
        WeatherBiome Biome { get; }

        /// <summary>0 = not here, 1 = fully here. Positions are world space.</summary>
        float EvaluateWeight(Vector3 position);
    }

    /// <summary>
    /// Global list of active biome sources. Sources add themselves while enabled, so they work no matter
    /// when the hub loads. Implement IBiomeSource and call Register for custom sources (procedural
    /// regions, tilemap lookups...).
    /// </summary>
    public static class BiomeSources {
        private static readonly List<IBiomeSource> Sources = new();

        public static IReadOnlyList<IBiomeSource> All => Sources;

        public static void Register(IBiomeSource source) {
            if (source != null && !Sources.Contains(source)) Sources.Add(source);
        }

        public static void Unregister(IBiomeSource source) => Sources.Remove(source);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Sources.Clear();
    }

    internal static class BiomeFalloff {
        /// <summary>1 up to <paramref name="core"/>, then a smooth fade to 0 over <paramref name="falloff"/>.</summary>
        public static float Weight(float distance, float core, float falloff) {
            if (distance <= core) return 1f;
            if (falloff <= 0f) return 0f;

            float t = Mathf.Clamp01((distance - core) / falloff);
            return 1f - t * t * (3f - 2f * t);
        }
    }
}