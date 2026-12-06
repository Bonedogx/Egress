using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// One thing an AudioZone moves: a tracker transform, optionally with an AudioSource, plus its own
    /// occlusion state. Single-emitter zones have one voice; multi-emitter zones have one per active point.
    /// </summary>
    public sealed class ZoneVoice {
        private readonly AudioOcclusionProbe probe = new AudioOcclusionProbe();
        private readonly AudioSourceOcclusionApplier applier;

        public Transform Tracker { get; }
        public AudioSource Source { get; }
        public float OcclusionRatio => probe.Ratio;

        public ZoneVoice(Transform tracker, AudioSource source) {
            Tracker = tracker;
            Source = source;
            if (source != null) applier = new AudioSourceOcclusionApplier(source);
        }

        /// <summary>Mutes or unmutes the AudioSource (no effect without one).</summary>
        public void SetMuted(bool muted) {
            if (Source != null) Source.mute = muted;
        }

        public void UpdateOcclusion(Vector3 listener, ZoneOcclusionSettings settings, float deltaTime, bool debug) {
            if (!settings.enabled) {
                probe.Reset();
                return;
            }

            float ratio = probe.Evaluate(listener, Tracker.position, settings, deltaTime, debug);
            applier?.Apply(ratio, settings);
        }

        /// <summary>Puts volume/filter back to their un-occluded values and clears the occlusion state.</summary>
        public void Release(ZoneOcclusionSettings settings) {
            if (settings.enabled) applier?.Restore(settings);
            probe.Reset();
        }
        
    }
}