using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Weather {
    /// <summary>
    /// Plays looping clips at accumulated volumes. One AudioSource per distinct clip; sources are created
    /// on first use, faded in and out, and stopped at silence. New loops start at a random point so layers
    /// do not line up.
    /// </summary>
    internal sealed class AudioFXRunner {
        private sealed class Entry {
            public AudioClip Clip;
            public AudioSource Source;
            public float Target;
            public float Smoothed;
        }

        private const float AudibleThreshold = 0.001f;

        private readonly Dictionary<AudioClip, Entry> entries = new();
        private readonly Transform parent;

        public AudioFXRunner(Transform parent) => this.parent = parent;

        public void BeginFrame() {
            foreach (Entry entry in entries.Values) entry.Target = 0f;
        }

        public void Accumulate(AudioClip clip, float volume) {
            if (clip == null || !(volume > 0f)) return;

            if (!entries.TryGetValue(clip, out Entry entry)) {
                entry = new Entry { Clip = clip };
                entries.Add(clip, entry);
            }

            entry.Target = Mathf.Min(1f, entry.Target + volume);
        }

        public void Apply(float deltaTime, float fadeSeconds, float masterVolume, AudioMixerGroup mixerGroup) {
            foreach (Entry entry in entries.Values) {
                entry.Smoothed = fadeSeconds <= 0f
                    ? entry.Target
                    : Mathf.MoveTowards(entry.Smoothed, entry.Target, deltaTime / fadeSeconds);

                if (entry.Smoothed > AudibleThreshold) {
                    EnsureSource(entry, mixerGroup);
                    entry.Source.volume = entry.Smoothed * masterVolume;
                    if (!entry.Source.isPlaying) {
                        entry.Source.time = Random.value * entry.Clip.length;
                        entry.Source.Play();
                    }
                } else if (entry.Source != null && entry.Source.isPlaying) {
                    entry.Source.Stop();
                }
            }
        }

        public void Dispose() {
            foreach (Entry entry in entries.Values) {
                if (entry.Source == null) continue;
                if (Application.isPlaying) Object.Destroy(entry.Source.gameObject);
                else Object.DestroyImmediate(entry.Source.gameObject);
            }

            entries.Clear();
        }

        private void EnsureSource(Entry entry, AudioMixerGroup mixerGroup) {
            if (entry.Source != null) return;

            var go = new GameObject($"Audio ({entry.Clip.name})");
            go.transform.SetParent(parent, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.clip = entry.Clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = mixerGroup;
            entry.Source = source;
        }
    }
}