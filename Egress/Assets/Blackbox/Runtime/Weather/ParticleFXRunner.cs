using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Spawns particle prefabs on demand and scales their emission with accumulated weight. One instance
    /// per distinct prefab, however many profiles use it. Instances are kept and re-used: they stop
    /// emitting at zero weight, let live particles finish, then deactivate.
    /// </summary>
    internal sealed class ParticleFXRunner {
        private sealed class Entry {
            public GameObject Prefab;
            public GameObject Instance;
            public ParticleSystem[] Systems;
            public float[] BaseRates;
            public Vector3 Offset;
            public bool Follow;
            public float Target;
            public float Smoothed;
        }

        private const float ActiveThreshold = 0.001f;

        private readonly Dictionary<GameObject, Entry> entries = new();
        private readonly Transform parent;

        public ParticleFXRunner(Transform parent) => this.parent = parent;

        public void BeginFrame() {
            foreach (Entry entry in entries.Values) entry.Target = 0f;
        }

        public void Accumulate(ParticleFXLayer layer, float weight) {
            if (layer == null || layer.Prefab == null) return;
            float contribution = weight * layer.Intensity;
            if (!(contribution > 0f)) return;

            if (!entries.TryGetValue(layer.Prefab, out Entry entry)) {
                entry = new Entry { Prefab = layer.Prefab };
                entries.Add(layer.Prefab, entry);
            }

            if (entry.Target <= 0f) { // first contributor this frame defines placement
                entry.Offset = layer.Offset;
                entry.Follow = layer.FollowTarget;
            }

            entry.Target = Mathf.Min(1f, entry.Target + contribution);
        }

        public void Apply(float deltaTime, float fadeSeconds) {
            foreach (Entry entry in entries.Values) {
                entry.Smoothed = fadeSeconds <= 0f
                    ? entry.Target
                    : Mathf.MoveTowards(entry.Smoothed, entry.Target, deltaTime / fadeSeconds);

                if (entry.Smoothed > ActiveThreshold) {
                    EnsureInstance(entry);
                    SetEmission(entry, entry.Smoothed);
                } else if (entry.Instance != null && entry.Instance.activeSelf) {
                    SetEmission(entry, 0f);
                    if (!AnyAlive(entry)) entry.Instance.SetActive(false);
                }
            }
        }

        public void Follow(Transform target) {
            if (target == null) return;
            foreach (Entry entry in entries.Values) {
                if (entry.Follow && entry.Instance != null && entry.Instance.activeSelf)
                    entry.Instance.transform.position = target.position + entry.Offset;
            }
        }

        public void Dispose() {
            foreach (Entry entry in entries.Values)
                if (entry.Instance != null) Destroy(entry.Instance);
            entries.Clear();
        }

        private void EnsureInstance(Entry entry) {
            if (entry.Instance == null) {
                entry.Instance = Object.Instantiate(entry.Prefab, parent, false);
                entry.Systems = entry.Instance.GetComponentsInChildren<ParticleSystem>(true);
                entry.BaseRates = new float[entry.Systems.Length];
                for (int i = 0; i < entry.Systems.Length; i++)
                    entry.BaseRates[i] = entry.Systems[i].emission.rateOverTimeMultiplier;
            }

            if (!entry.Instance.activeSelf) entry.Instance.SetActive(true);
        }

        private static void SetEmission(Entry entry, float weight) {
            bool on = weight > ActiveThreshold;
            for (int i = 0; i < entry.Systems.Length; i++) {
                ParticleSystem system = entry.Systems[i];
                if (system == null) continue;

                ParticleSystem.EmissionModule emission = system.emission;
                emission.enabled = on;
                emission.rateOverTimeMultiplier = entry.BaseRates[i] * weight;
                if (on && !system.isPlaying) system.Play(false);
            }
        }

        private static bool AnyAlive(Entry entry) {
            for (int i = 0; i < entry.Systems.Length; i++)
                if (entry.Systems[i] != null && entry.Systems[i].IsAlive(false)) return true;
            return false;
        }

        private static void Destroy(Object target) {
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}