using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Blends URP post-processing profiles in and out by weather weight, using one global Volume per
    /// distinct profile. The camera's Volume Mask must include the layer these volumes live on.
    /// </summary>
    internal sealed class VolumeFXRunner {
        private sealed class Entry {
            public VolumeProfile Profile;
            public Volume Volume;
            public float Target;
            public float Smoothed;
        }

        private const float ActiveThreshold = 0.001f;

        private readonly Dictionary<VolumeProfile, Entry> entries = new();
        private readonly Transform parent;

        public VolumeFXRunner(Transform parent) => this.parent = parent;

        public void BeginFrame() {
            foreach (Entry entry in entries.Values) entry.Target = 0f;
        }

        public void Accumulate(VolumeFXLayer layer, float weight) {
            if (layer == null || layer.Profile == null) return;
            float contribution = weight * layer.Weight;
            if (!(contribution > 0f)) return;

            if (!entries.TryGetValue(layer.Profile, out Entry entry)) {
                entry = new Entry { Profile = layer.Profile };
                entries.Add(layer.Profile, entry);
            }

            entry.Target = Mathf.Min(1f, entry.Target + contribution);
        }

        public void Apply(float deltaTime, float fadeSeconds, float priority) {
            foreach (Entry entry in entries.Values) {
                entry.Smoothed = fadeSeconds <= 0f
                    ? entry.Target
                    : Mathf.MoveTowards(entry.Smoothed, entry.Target, deltaTime / fadeSeconds);

                if (entry.Smoothed > ActiveThreshold) {
                    EnsureVolume(entry);
                    entry.Volume.priority = priority;
                    entry.Volume.weight = entry.Smoothed;
                    entry.Volume.enabled = true;
                } else if (entry.Volume != null) {
                    entry.Volume.weight = 0f;
                    entry.Volume.enabled = false;
                }
            }
        }

        public void Dispose() {
            foreach (Entry entry in entries.Values) {
                if (entry.Volume == null) continue;
                if (Application.isPlaying) Object.Destroy(entry.Volume.gameObject);
                else Object.DestroyImmediate(entry.Volume.gameObject);
            }

            entries.Clear();
        }

        private void EnsureVolume(Entry entry) {
            if (entry.Volume != null) return;

            var go = new GameObject($"Volume ({entry.Profile.name})");
            go.transform.SetParent(parent, false);
            Volume volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = entry.Profile;
            entry.Volume = volume;
        }
    }
}