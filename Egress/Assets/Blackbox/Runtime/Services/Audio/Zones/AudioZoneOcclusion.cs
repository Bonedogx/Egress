using System;
using Blackbox.Core.Extensions;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    [Serializable]
    public class ZoneOcclusionSettings {
        public bool enabled;
        [Tooltip("Layers that block sound.")]
        public LayerMask layers = ~0;
        [Range(0f, 1f), Tooltip("Volume multiplier applied when fully occluded.")]
        public float volumeMultiplier = 0.5f;
        [Range(10f, 22000f), Tooltip("Low-pass cutoff (Hz) when fully occluded.")]
        public float occludedCutoff = 1200f;
        [Range(10f, 22000f), Tooltip("Low-pass cutoff (Hz) when not occluded.")]
        public float defaultCutoff = 22000f;
        [Range(1, 16), Tooltip("Rays per check. More rays give a smoother occlusion value.")]
        public int resolution = 4;
        [Min(0f), Tooltip("Radius the extra rays are spread over around the emitter-listener line.")]
        public float sampleRadius = 0.5f;
        [Min(0f), Tooltip("How fast the occlusion value moves (units per second). 0 = instant.")]
        public float smoothingSpeed = 6f;
    }

    /// <summary>Estimates how blocked the line between a listener and an emitter is (0 = clear, 1 = fully blocked).</summary>
    public sealed class AudioOcclusionProbe {
        public float Ratio { get; private set; }

        public void Reset() => Ratio = 0f;

        public float Evaluate(Vector3 listener, Vector3 emitter, ZoneOcclusionSettings settings, float deltaTime, bool debug) {
            Vector3 direction = emitter - listener;
            float length = direction.magnitude;
            float target = 0f;

            if (length > 0.01f) {
                direction /= length;
                Vector3 helper = Mathf.Abs(direction.y) > 0.99f ? Vector3.right : Vector3.up;
                Vector3 right = Vector3.Cross(helper, direction).normalized;
                Vector3 up = Vector3.Cross(direction, right);

                int rays = Mathf.Max(1, settings.resolution);
                int blocked = 0;
                for (int i = 0; i < rays; i++) {
                    Vector3 offset = Vector3.zero;
                    if (i > 0 && settings.sampleRadius > 0f) {
                        float angle = (i - 1) / (float)(rays - 1) * Mathf.PI * 2f;
                        offset = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * settings.sampleRadius;
                    }

                    Vector3 from = listener + offset, to = emitter + offset;
                    bool hit = Physics.Linecast(from, to, settings.layers, QueryTriggerInteraction.Ignore);
                    if (hit) blocked++;
                    if (debug) Debug.DrawLine(from, to, hit ? Color.red : Color.yellow);
                }

                target = blocked / (float)rays;
            }

            Ratio = settings.smoothingSpeed <= 0f
                ? target
                : Mathf.MoveTowards(Ratio, target, settings.smoothingSpeed * deltaTime);
            return Ratio;
        }
    }

    /// <summary>Drives an AudioSource's volume and low-pass cutoff from an occlusion ratio, and can undo it.</summary>
    public sealed class AudioSourceOcclusionApplier {
        private readonly AudioSource source;
        private readonly AudioLowPassFilter lowPass;
        private readonly float baseVolume;

        public AudioSourceOcclusionApplier(AudioSource source) {
            this.source = source;
            baseVolume = source.volume;
            lowPass = source.gameObject.GetOrAdd<AudioLowPassFilter>();
        }

        public void Apply(float ratio, ZoneOcclusionSettings settings) {
            source.volume = Mathf.Lerp(baseVolume, baseVolume * settings.volumeMultiplier, ratio);

            // Interpolate in log space: hearing (and filter cutoffs) are logarithmic.
            float logCutoff = Mathf.Lerp(Mathf.Log(settings.defaultCutoff), Mathf.Log(settings.occludedCutoff), ratio);
            lowPass.cutoffFrequency = Mathf.Exp(logCutoff);
        }

        public void Restore(ZoneOcclusionSettings settings) {
            source.volume = baseVolume;
            lowPass.cutoffFrequency = settings.defaultCutoff;
        }
    }
}