using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    public enum BiomeDistanceMode {
        Full3D,
        /// <summary>Ignores height. For most 3D games.</summary>
        HorizontalXZ,
        /// <summary>Ignores depth. For 2D games.</summary>
        PlaneXY
    }

    /// <summary>
    /// A biome centred on this object. Full weight within <c>Core Radius</c>, fading smoothly to zero over
    /// <c>Falloff Distance</c>. Good for large regions that melt into each other.
    /// </summary>
    [AddComponentMenu("Blackbox/Weather/Biome Point")]
    public class BiomePoint : MonoBehaviour, IBiomeSource {
        [Title("Biome Point")]
        [SerializeField] private WeatherBiome biome;
        [SerializeField, Min(0f)] private float coreRadius = 10f;
        [SerializeField, Min(0f)] private float falloffDistance = 40f;
        [SerializeField] private BiomeDistanceMode distanceMode = BiomeDistanceMode.HorizontalXZ;

        public WeatherBiome Biome => biome;

        private void OnEnable() => BiomeSources.Register(this);
        private void OnDisable() => BiomeSources.Unregister(this);

        public float EvaluateWeight(Vector3 position) {
            if (biome == null) return 0f;

            Vector3 delta = position - transform.position;
            switch (distanceMode) {
                case BiomeDistanceMode.HorizontalXZ: delta.y = 0f; break;
                case BiomeDistanceMode.PlaneXY: delta.z = 0f; break;
            }

            return BiomeFalloff.Weight(delta.magnitude, coreRadius, falloffDistance);
        }

        private void OnDrawGizmosSelected() {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 1f);
            Gizmos.DrawWireSphere(transform.position, coreRadius);
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, coreRadius + falloffDistance);
        }
    }
}