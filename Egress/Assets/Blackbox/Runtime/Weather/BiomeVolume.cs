using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// A biome shaped by colliders on this object or its children (3D or 2D). Full weight inside, fading
    /// to zero over <c>Blend Distance</c> outside. Colliders should be triggers; mesh colliders must be
    /// convex. Collider2D shapes are tested on the XY plane.
    /// </summary>
    [AddComponentMenu("Blackbox/Weather/Biome Volume")]
    public class BiomeVolume : MonoBehaviour, IBiomeSource {
        [Title("Biome Volume")]
        [SerializeField] private WeatherBiome biome;
        [SerializeField, Min(0f), Tooltip("Distance outside the collider over which the biome fades out.")]
        private float blendDistance = 5f;

        private Collider[] colliders = System.Array.Empty<Collider>();
        private Collider2D[] colliders2D = System.Array.Empty<Collider2D>();

        public WeatherBiome Biome => biome;
        public float BlendDistance { get => blendDistance; set => blendDistance = Mathf.Max(0f, value); }

        private void OnEnable() {
            RefreshColliders();
            BiomeSources.Register(this);
        }

        private void OnDisable() => BiomeSources.Unregister(this);

        private void Reset() {
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.isTrigger = true;
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.isTrigger = true;
        }

        /// <summary>Call after adding or removing colliders at runtime.</summary>
        public void RefreshColliders() {
            colliders = GetComponentsInChildren<Collider>();
            colliders2D = GetComponentsInChildren<Collider2D>();

            foreach (Collider c in colliders) {
                if (c is MeshCollider { convex: false })
                    CustomLogger.LogWarning(true, $"BiomeVolume '{name}': mesh collider '{c.name}' must be Convex to measure distance.");
            }
        }

        public float EvaluateWeight(Vector3 position) {
            if (biome == null) return 0f;

            float nearest = float.MaxValue;

            foreach (Collider c in colliders) {
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                if (c is MeshCollider { convex: false }) continue;
                nearest = Mathf.Min(nearest, Vector3.Distance(position, c.ClosestPoint(position)));
            }

            if (colliders2D.Length > 0) {
                Vector2 point = position;
                foreach (Collider2D c in colliders2D) {
                    if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                    nearest = c.OverlapPoint(point) ? 0f : Mathf.Min(nearest, Vector2.Distance(point, c.ClosestPoint(point)));
                }
            }

            return nearest == float.MaxValue ? 0f : BiomeFalloff.Weight(nearest, 0f, blendDistance);
        }

        private void OnDrawGizmosSelected() {
            foreach (Collider c in GetComponentsInChildren<Collider>()) {
                Bounds b = c.bounds;
                Gizmos.color = new Color(0.3f, 1f, 0.5f, 1f);
                Gizmos.DrawWireCube(b.center, b.size);
                Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.35f);
                Gizmos.DrawWireCube(b.center, b.size + Vector3.one * (blendDistance * 2f));
            }
        }
    }
}