using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// Spawns a pooled copy of a template AudioSource at each point while the target is in range and
    /// despawns it when the target leaves. The template should be inactive (AudioZone handles that).
    /// </summary>
    public sealed class MultiEmitterSet : IDisposable {
        private readonly AudioSource template;
        private readonly Transform parent;
        private readonly ObjectPool<AudioSource> pool;
        private readonly List<ZoneVoice> voices = new List<ZoneVoice>();
        private readonly ZoneOcclusionSettings occlusion;

        private Vector3[] points = Array.Empty<Vector3>();
        private ZoneVoice[] slots = Array.Empty<ZoneVoice>();

        public IReadOnlyList<ZoneVoice> Voices => voices;

        public MultiEmitterSet(AudioSource template, Transform parent, ZoneOcclusionSettings occlusion) {
            this.template = template;
            this.parent = parent;
            this.occlusion = occlusion;
            pool = new ObjectPool<AudioSource>(Create, OnGet, OnRelease, OnDestroyEmitter, false, 4, 64);
        }

        /// <summary>Replaces the point positions. Active emitters follow their point; emitters for removed points despawn.</summary>
        public void SetPoints(IReadOnlyList<Vector3> worldPoints) {
            int count = worldPoints.Count;
            for (int i = count; i < slots.Length; i++) Despawn(i);

            if (slots.Length != count) Array.Resize(ref slots, count);
            if (points.Length != count) points = new Vector3[count];

            for (int i = 0; i < count; i++) {
                points[i] = worldPoints[i];
                if (slots[i] != null) slots[i].Tracker.position = points[i];
            }
        }

        /// <summary>Spawns/despawns emitters for the target position. Returns how many are active.</summary>
        public int Tick(Vector3 target, float triggerDistance) {
            float limitSqr = float.IsInfinity(triggerDistance) ? float.PositiveInfinity : triggerDistance * triggerDistance;

            for (int i = 0; i < points.Length; i++) {
                bool inRange = (points[i] - target).sqrMagnitude <= limitSqr;
                if (inRange && slots[i] == null) Spawn(i);
                else if (!inRange && slots[i] != null) Despawn(i);
            }

            return voices.Count;
        }

        public void ReleaseAll() {
            for (int i = 0; i < slots.Length; i++) Despawn(i);
        }

        public void Dispose() {
            ReleaseAll();
            pool.Clear();
        }

        private void Spawn(int index) {
            AudioSource source = pool.Get();
            source.transform.position = points[index];

            var voice = new ZoneVoice(source.transform, source);
            slots[index] = voice;
            voices.Add(voice);

            if (!source.isPlaying) source.Play();
        }

        private void Despawn(int index) {
            ZoneVoice voice = slots[index];
            if (voice == null) return;

            voice.Release(occlusion);
            voices.Remove(voice);
            slots[index] = null;
            pool.Release(voice.Source);
        }

        private AudioSource Create() {
            AudioSource clone = Object.Instantiate(template, parent);
            clone.gameObject.name = template.name + " (Zone Emitter)";
            return clone;
        }

        private static void OnGet(AudioSource source) => source.gameObject.SetActive(true);

        private static void OnRelease(AudioSource source) {
            source.Stop();
            source.gameObject.SetActive(false);
        }

        private static void OnDestroyEmitter(AudioSource source) {
            if (source != null) Object.Destroy(source.gameObject);
        }
    }
}