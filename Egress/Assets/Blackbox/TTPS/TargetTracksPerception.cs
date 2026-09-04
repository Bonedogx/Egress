using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.TTPS {
    /// <summary>
    /// Crytek TTPS Classification: Defines the specific sensory modality and threat level 
    /// of an incoming perceivable event (Stimulus).
    /// </summary>
    public enum StimType {
        //Direct visual contact within the AI's central fov cone (Fastest accumulation).
        VisualPrimary, 
        //Indirect or glance visual contact within peripheral bounds (Slower accumulation).
        VisualPeripheral, 
        //Low-to-medium priority auditory signature typically tied to locomotion footsteps.
        AudioMovement, 
        //>High-priority, aggressive auditory signature (e.g., weapon fire, explosions).
        AudioLoud
    }
    
    /// <summary>
    /// Centralized Broker / Perception Manager.
    /// Handles the global distribution of sensory stimuli from the world down to 
    /// listening <see cref="PerceptionAgent"/> instances without tight architectural coupling.
    /// </summary>
    public static class PerceptionHub {
        #region Private Fields
        private static readonly List<PerceptionAgent> agents = new();
        #endregion
        
        #region Public Fields
        public static event Action<Stim, Transform> StimEmitted;
        #endregion
        
        #region Public API
        public static void Register(PerceptionAgent agent) => agents.Add(agent);
        public static void UnRegister(PerceptionAgent agent) => agents.Remove(agent);
        
        /// <summary>
        /// Broadcasts an environmental event payload globally.
        /// Filters and delivers the signal to individual agent receptors.
        /// </summary>
        /// <param name="stim">The structural properties of the sensory event.</param>
        /// <param name="observer">Optional: The source entity / perpetrator causing the event.</param>
        public static void Emit(Stim stim, Transform observer = null) {
            StimEmitted?.Invoke(stim, observer);
            foreach (var a in agents) a.Receive(stim, observer);
        }
        #endregion
    }
    
    /// <summary>
    /// Target Track Data Structure.
    /// Represents an agent's internal awareness record of a specific distinct entity.
    /// Accumulates multiple sensory signals over time to calculate an aggregated threat level.
    /// </summary>
    public class TargetTrack {
        #region Public Fields
        public Transform Target;

        public Vector3 LastKnownPosition; 
        #endregion
        
        #region Private Fields
        /// <summary>
        /// Sensory Channels: Dictionary maps unique modalities to their distinct 
        /// mathematical awareness behaviors over time.
        /// </summary>
        readonly Dictionary<StimType, Envelope> envelopes = new();
        #endregion
        
        #region Public API
        /// <summary>
        /// Highest perceived urgency/threat value across all sensory modalities.
        /// Typically used by the AI's state machine to dictate transitions (e.g., Idle -> Suspicious -> Alert).
        /// </summary>
        /// <value>The highest calculated float value found inside active envelopes.</value>
        public float Score {
            get {
                var max = 0f;
                foreach (var e in envelopes.Values)
                    if (e.Value > max) max = e.Value;
                return max;
            }
        }
        
        /// <summary>
        /// Feeds a physical world sensation into the tracking registry.
        /// Updates coordinates and alters the internal response curves of the track.
        /// </summary>
        /// <param name="type">Sensory modality classification.</param>
        /// <param name="peak">The absolute ceiling limit value of this awareness type.</param>
        /// <param name="attack">Ramp-up time duration (seconds) from 0 to peak.</param>
        /// <param name="release">Decay/Cool-down duration (seconds) back down to 0 when signal is lost.</param>
        /// <param name="pos">The world coordinate position origin of the incoming signal.</param>
        public void Feed(StimType type, float peak, float attack, float release, Vector3 pos) {
            LastKnownPosition = pos;

            if (!envelopes.TryGetValue(type, out var env)) {
                env = new Envelope();
                envelopes[type] = env;
            }
            
            env.Configure(peak, attack, release);
        }
        
        /// <summary>
        /// Updates the state of a specific stimulus tracking curve over a single frame interval.
        /// </summary>
        /// <param name="type">The sensory channel curve to step forward.</param>
        /// <param name="stimulated">True if actively receiving sensory updates, false if decaying.</param>
        /// <param name="dt">Frame step delta time slice (typically <see cref="Time.deltaTime"/>).</param>
        public void Tick(StimType type, bool stimulated, float dt) {
            if (envelopes.TryGetValue(type, out var env)) env.Tick(stimulated, dt);
        }
        #endregion
    }
    
    /// <summary>
    /// Linear Attack-Release Signal Processing Envelope.
    /// Simulates a simplified linear variant of an ADSR envelope curve to smooth sensory reaction.
    /// Prevents instantaneous binary switching between "aware" and "unaware".
    /// </summary>
    public class Envelope {
        #region Private Fields
        private float value, peak, attackRate, releaseRate;
        #endregion
        
        #region Public Fields
        /// <summary>The absolute current awareness/threat accumulation rating.</summary>
        public float Value => value;
        #endregion
        
        #region Public API
        /// <summary>
        /// Sets up or mutates the rate metrics of the envelope curve.
        /// Converts simple human-readable durations into change rates per second.
        /// </summary>
        /// <param name="p">Target maximum scale saturation point.</param>
        /// <param name="attack">Duration in seconds required to ascend completely to peak.</param>
        /// <param name="release">Duration in seconds required to descend completely to zero.</param>
        public void Configure(float p, float attack, float release) {
            peak = p;
            attackRate = p / Mathf.Max(attack, 0.01f);
            releaseRate = p / Mathf.Max(release, 0.01f);
        }
        
        /// <summary>
        /// Process loop update stepping for the envelope calculation.
        /// </summary>
        /// <param name="stimulated">If true, scales up via the Attack rate. If false, decays via Release rate.</param>
        /// <param name="dt">Time variation modifier since last tick execution.</param>
        public void Tick(bool stimulated, float dt) {
            if (stimulated) value = Mathf.Min(peak, value + attackRate * dt);
            else value = Mathf.Max(0f, value - releaseRate * dt);
        }
        #endregion
    }
    
    /// <summary>
    /// Structural data representation of a perceivable event (Stimulus).
    /// Immutable transactional structure passed into the system when an environmental event triggers.
    /// </summary>
    public struct Stim {
        #region Stim Data
        /// <summary>The sensory channel classification mapping.</summary>
        public StimType Type { get; }
        /// <summary>The transform component identity of the physical instigator object.</summary>
        public Transform Source { get; }
        /// <summary>The global position coordinates where the sensory flash occurred.</summary>
        public Vector3 Position { get; }
        /// <summary>Radial field distance/cutoff boundary of the sensory dispersion.</summary>
        public float Radius { get; }
        #endregion
        
        #region Stim Constructor
        /// <summary>
        /// Factory constructor for building custom stimulus payloads.
        /// </summary>
        /// <param name="type">Sensation taxonomy category.</param>
        /// <param name="source">The generating object instance.</param>
        /// <param name="position">Spatial coordinate source.</param>
        /// <param name="radius">Operational range limit.</param>
        public Stim(StimType type, Transform source, Vector3 position, float radius) {
            Type = type;
            Source = source;
            Position = position;
            Radius = radius;
        }
        #endregion
    }
}