using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Blackbox.Runtime.AI.TTPS {
    /// <summary>Sensory channel / threat classification of a stimulus.</summary>
    public enum StimType {
        VisualPrimary,
        VisualPeripheral,
        AudioMovement,
        AudioLoud
    }

    /// <summary>Coarse awareness level derived from the best track's score.</summary>
    public enum AwarenessState { Unaware, Suspicious, Alert }

    /// <summary>
    /// Immutable description of a perceivable event. Intensity is sense-specific:
    /// sight = visibility fraction x stealth, hearing = loudness (scales audible range).
    /// </summary>
    public readonly struct Stim {
        public StimType Type { get; }
        public Transform Source { get; }
        public Vector3 Position { get; }
        public float Radius { get; }
        public float Intensity { get; }
        public int TeamId { get; }

        public Stim(StimType type, Transform source, Vector3 position, float radius,
            float intensity = 1f, int teamId = -1) {
            Type = type;
            Source = source;
            Position = position;
            Radius = radius;
            Intensity = intensity;
            TeamId = teamId;
        }
    }

    /// <summary>
    /// Broker for stimuli. Broadcast (Emit) is for omnidirectional events like sound; sight is delivered
    /// straight to the observing agent (EmitTo) so it never fans out to every agent.
    /// </summary>
    public static class PerceptionHub {
        #region Private Fields
        [AutoStaticsCleanup]
        private static readonly List<PerceptionAgent> agents = new();
        #endregion

        #region Public Fields
        [AutoStaticsCleanup]
        public static event Action<Stim, Transform> StimEmitted;
        #endregion

        #region Lifecycle
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            agents.Clear();
            StimEmitted = null;
        }
        #endregion

        #region Public API
        
        public static void Register(PerceptionAgent agent) {
            if (!agents.Contains(agent)) agents.Add(agent);
        }
        
        public static void UnRegister(PerceptionAgent agent) => agents.Remove(agent);

        /// <summary>Broadcasts to every registered agent. Each agent's senses decide whether it is heard.</summary>
        public static void Emit(Stim stim, Transform observer = null) {
            StimEmitted?.Invoke(stim, observer);
            for (int i = 0; i < agents.Count; i++) agents[i].Receive(stim);
        }

        /// <summary>Delivers to a single agent (used by active senses such as sight).</summary>
        public static void EmitTo(PerceptionAgent agent, Stim stim) {
            StimEmitted?.Invoke(stim, agent.transform);
            agent.Receive(stim);
        }
        #endregion
    }

    /// <summary>
    /// Linear attack/release envelope. The ceiling can sit below the full peak (distance/stealth), while
    /// ramp speed stays defined by "seconds to reach full peak".
    /// </summary>
    public class Envelope {
        private float value, ceiling, attackRate, releaseRate;

        public float Value => value;

        public void Configure(float newCeiling, float fullPeak, float attackSeconds, float releaseSeconds) {
            ceiling = newCeiling;
            attackRate = fullPeak / Mathf.Max(attackSeconds, 0.01f);
            releaseRate = fullPeak / Mathf.Max(releaseSeconds, 0.01f);
        }

        public void Tick(bool stimulated, float dt) {
            if (stimulated) {
                // Above the ceiling (target moved away / got stealthier): bleed down instead of snapping.
                value = value > ceiling
                    ? Mathf.Max(ceiling, value - releaseRate * dt)
                    : Mathf.Min(ceiling, value + attackRate * dt);
            }
            else {
                value = Mathf.Max(0f, value - releaseRate * dt);
            }
        }
    }

    /// <summary>
    /// An agent's awareness record of one entity. Each channel remembers its own position, accuracy and
    /// freshness, so a vague footstep can't overwrite an accurate sighting.
    /// </summary>
    public class TargetTrack {
        private sealed class Channel {
            public readonly Envelope Envelope = new();
            public Vector3 Position;
            public float Accuracy;
            public float LastFedTime = float.NegativeInfinity;
            public float HoldUntil = float.NegativeInfinity;
        }

        public static readonly int StimTypeCount = Enum.GetValues(typeof(StimType)).Length;

        private readonly Channel[] channels = new Channel[StimTypeCount];

        public Transform Target;

        /// <summary>Position from the channel with the highest accuracy x freshness.</summary>
        public Vector3 LastKnownPosition { get; private set; }

        /// <summary>0-1 confidence in <see cref="LastKnownPosition"/>; decays over the memory time.</summary>
        public float PositionConfidence { get; private set; }

        public float LastStimTime { get; private set; } = float.NegativeInfinity;

        /// <summary>True while any channel is still being actively stimulated.</summary>
        public bool IsPerceiving { get; private set; }

        internal bool Spotted { get; set; }

        /// <summary>Highest perceived urgency across all channels.</summary>
        public float Score {
            get {
                float max = 0f;
                for (int i = 0; i < channels.Length; i++) {
                    Channel c = channels[i];
                    if (c != null && c.Envelope.Value > max) max = c.Envelope.Value;
                }
                return max;
            }
        }

        public void Feed(StimType type, float ceiling, float fullPeak, float attack, float release,
            float accuracy, Vector3 position, float now, float holdSeconds) {
            Channel c = channels[(int)type] ??= new Channel();
            c.Envelope.Configure(ceiling, fullPeak, attack, release);
            c.Position = position;
            c.Accuracy = accuracy;
            c.LastFedTime = now;
            c.HoldUntil = now + holdSeconds;
            LastStimTime = now;
        }

        public void Tick(float dt, float now, float memorySeconds) {
            IsPerceiving = false;
            float memory = Mathf.Max(memorySeconds, 0.01f);
            float bestConfidence = -1f;
            Vector3 bestPosition = LastKnownPosition;

            for (int i = 0; i < channels.Length; i++) {
                Channel c = channels[i];
                if (c == null) continue;

                bool stimulated = now <= c.HoldUntil;
                c.Envelope.Tick(stimulated, dt);
                if (stimulated) IsPerceiving = true;

                float confidence = c.Accuracy * (1f - Mathf.Clamp01((now - c.LastFedTime) / memory));
                if (confidence > bestConfidence) {
                    bestConfidence = confidence;
                    bestPosition = c.Position;
                }
            }

            if (bestConfidence >= 0f) {
                LastKnownPosition = bestPosition;
                PositionConfidence = bestConfidence;
            }
        }

        /// <summary>Gone once the score is zero AND nothing has been sensed for the memory duration.</summary>
        public bool IsExpired(float now, float memorySeconds) =>
            Score <= 0.0001f && now - LastStimTime > memorySeconds;
    }
}