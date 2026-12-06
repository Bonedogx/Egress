using System;
using UnityEngine;

namespace Blackbox.Runtime.AI.TTPS {
    /// <summary>Envelope + falloff tuning for one stimulus channel.</summary>
    [Serializable]
    public struct ChannelSettings {
        [Tooltip("Awareness ceiling at full gain.")]
        public float peak;
        [Tooltip("Seconds to climb from 0 to the full peak while stimulated.")]
        public float attackSeconds;
        [Tooltip("Seconds to fall from the full peak to 0 once the stimulus stops.")]
        public float releaseSeconds;
        [Tooltip("Gain by normalized distance (x: 0 = on top of the agent, 1 = edge of range).")]
        public AnimationCurve distanceFalloff;
        [Range(0f, 1f), Tooltip("How trustworthy the stimulus position is (sight ~1, sound ~0.4).")]
        public float positionAccuracy;
        [Min(0f), Tooltip("How long a single stimulus keeps the channel 'active' (useful for one-shot sounds).")]
        public float holdSeconds;

        public float Evaluate(float normalizedDistance) {
            if (distanceFalloff == null || distanceFalloff.length == 0) return 1f;
            return Mathf.Clamp01(distanceFalloff.Evaluate(Mathf.Clamp01(normalizedDistance)));
        }

        public static ChannelSettings Create(float peak, float attack, float release, float accuracy,
            float hold = 0f, float farGain = 0.35f) => new ChannelSettings {
            peak = peak,
            attackSeconds = attack,
            releaseSeconds = release,
            positionAccuracy = accuracy,
            holdSeconds = hold,
            distanceFalloff = AnimationCurve.Linear(0f, 1f, 1f, farGain)
        };
    }

    /// <summary>
    /// A pluggable sense, created as an asset and listed in a <see cref="PerceptionProfile"/> (same pattern as
    /// EQS tests). Senses are shared assets, so they hold configuration only, never per-agent state.
    /// Active senses (sight) generate stimuli in <see cref="Scan"/>; passive senses (hearing) just score them.
    /// </summary>
    public abstract class SenseConfig : ScriptableObject {
        /// <summary>True if the agent should call <see cref="Scan"/> on this sense.</summary>
        public virtual bool ScansActively => false;

        /// <summary>Seconds between scans (agents stagger their first scan).</summary>
        public virtual float ScanInterval => 0f;

        public abstract bool Handles(StimType type);
        public abstract bool TryGetChannel(StimType type, out ChannelSettings channel);

        /// <summary>0-1+ gain for a stimulus as perceived by this agent. 0 = not perceived at all.</summary>
        public abstract float ComputeGain(PerceptionAgent agent, in Stim stim);

        public virtual void Scan(PerceptionAgent agent) { }
        public virtual void DrawGizmos(PerceptionAgent agent) { }
    }
}