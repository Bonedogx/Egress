using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Blackbox.Runtime.AI.TTPS {
    /// <summary>
    /// Owns an agent's tracks and awareness. Pure perception: it never rotates the transform or touches
    /// materials (see PerceptionFaceTarget / PerceptionAwarenessIndicator for optional add-ons).
    /// All tuning lives in the assigned <see cref="PerceptionProfile"/>.
    /// </summary>
    [AddComponentMenu("Blackbox/TTPS/Perception Agent")]
    public class PerceptionAgent : MonoBehaviour {
        #region Inspector
        [Title("Perception Agent")]
        [Required("Assign a Perception Profile.")]
        [SerializeField] private PerceptionProfile profile;
        [SerializeField] private int teamId;
        [Tooltip("Optional. Overrides the eye position and direction (e.g. a head bone).")]
        [SerializeField] private Transform eye;
        [SerializeField] private float eyeHeight = 1f;
        [SerializeField] private bool drawGizmos = true;
        #endregion

        #region Events
        /// <summary>(previous, new) whenever awareness changes.</summary>
        public event Action<AwarenessState, AwarenessState> AwarenessChanged;

        /// <summary>A target is being actively perceived at or above the alert threshold.</summary>
        public event Action<Transform> TargetSpotted;

        /// <summary>A spotted target is no longer actively perceived. Passes its last known position.</summary>
        public event Action<Transform, Vector3> TargetLost;
        #endregion

        #region Public State
        public AwarenessState Awareness { get; private set; }
        public bool IsHighAlert => Awareness == AwarenessState.Alert;

        // Snapshot of the highest-scoring track, refreshed every LateUpdate.
        public Transform BestTarget { get; private set; }
        public float BestScore { get; private set; }
        public Vector3 BestLastKnownPosition { get; private set; }
        public float BestPositionConfidence { get; private set; }
        public bool IsPerceivingBestTarget { get; private set; }

        public PerceptionProfile Profile => profile;
        public int TeamId => teamId;
        public IReadOnlyCollection<TargetTrack> Tracks => tracks.Values;

        public Vector3 EyePosition => eye ? eye.position : transform.position + Vector3.up * eyeHeight;
        public Vector3 EyeForward => eye ? eye.forward : transform.forward;
        #endregion

        #region Private Fields
        private readonly Dictionary<Transform, TargetTrack> tracks = new();
        private readonly List<TargetTrack> trackBuffer = new();
        private readonly List<Transform> removeBuffer = new();
        private readonly SenseConfig[] senseByType = new SenseConfig[TargetTrack.StimTypeCount];
        private readonly List<SenseConfig> scanningSenses = new();
        private readonly List<float> nextScanTimes = new();
        private bool latchedAlert;
        #endregion

        #region Unity Lifecycle
        private void OnEnable() {
            PerceptionHub.Register(this);
            BuildSenseMap();
        }

        private void OnDisable() {
            PerceptionHub.UnRegister(this);
            tracks.Clear();
            latchedAlert = false;
            Awareness = AwarenessState.Unaware;
            BestTarget = null;
        }

        private void LateUpdate() {
            if (profile == null) return;

            float time = Time.time;
            ScanSenses(time);
            TickTracks(time, Time.deltaTime);
            SelectBestTrack();
            UpdateAwareness();
        }

        private void OnDrawGizmosSelected() {
            if (!drawGizmos || profile == null) return;

            foreach (SenseConfig sense in profile.Senses) {
                if (sense != null) sense.DrawGizmos(this);
            }

            if (!Application.isPlaying) return;

            foreach (TargetTrack track in tracks.Values) {
                Gizmos.color = new Color(1f, track.IsPerceiving ? 0.2f : 0.85f, 0.15f,
                    Mathf.Clamp01(0.2f + track.PositionConfidence));
                Gizmos.DrawWireSphere(track.LastKnownPosition, 0.3f);
                Gizmos.DrawLine(EyePosition, track.LastKnownPosition);
            }
        }
        #endregion

        #region Public API
        public void SetProfile(PerceptionProfile newProfile) {
            profile = newProfile;
            tracks.Clear();
            BuildSenseMap();
        }

        public void SetNewAwareness(AwarenessState newState) {
            AwarenessChanged?.Invoke(Awareness, newState);
            Awareness = newState;
        }

        public bool CanPerceive(PerceptionTarget target) {
            if (target == null || !target.isActiveAndEnabled || target.transform == transform) return false;
            return !(profile.IgnoreSameTeam && target.TeamId == teamId);
        }

        public bool TryGetTrack(Transform target, out TargetTrack track) => tracks.TryGetValue(target, out track);

        /// <summary>Drops everything the agent knows about a target (e.g. after it respawns).</summary>
        public void Forget(Transform target) => tracks.Remove(target);

        public void ForgetAll() => tracks.Clear();

        /// <summary>Entry point for any stimulus (called by the hub and by active senses).</summary>
        public void Receive(in Stim stim) {
            if (profile == null || !stim.Source || stim.Source == transform) return;
            if (profile.IgnoreSameTeam && stim.TeamId >= 0 && stim.TeamId == teamId) return;

            SenseConfig sense = senseByType[(int)stim.Type];
            if (sense == null || !sense.TryGetChannel(stim.Type, out ChannelSettings channel)) return;

            float gain = sense.ComputeGain(this, stim);
            if (gain <= 0f) return;

            if (!tracks.TryGetValue(stim.Source, out TargetTrack track)) {
                track = new TargetTrack { Target = stim.Source };
                tracks[stim.Source] = track;
            }

            // Holds cover the gap between staggered scans so envelopes don't flicker between them.
            float hold = Mathf.Max(channel.holdSeconds, sense.ScanInterval * 1.5f);
            track.Feed(stim.Type, channel.peak * gain, channel.peak, channel.attackSeconds, channel.releaseSeconds,
                channel.positionAccuracy, stim.Position, Time.time, hold);
        }
        #endregion

        #region Private API
        private void BuildSenseMap() {
            Array.Clear(senseByType, 0, senseByType.Length);
            scanningSenses.Clear();
            nextScanTimes.Clear();
            if (profile == null) return;

            foreach (SenseConfig sense in profile.Senses) {
                if (sense == null) continue;

                for (int t = 0; t < senseByType.Length; t++) {
                    if (senseByType[t] == null && sense.Handles((StimType)t)) senseByType[t] = sense;
                }

                if (!sense.ScansActively) continue;
                scanningSenses.Add(sense);
                nextScanTimes.Add(Time.time + Random.Range(0f, sense.ScanInterval)); // stagger agents
            }
        }

        private void ScanSenses(float now) {
            for (int i = 0; i < scanningSenses.Count; i++) {
                if (now < nextScanTimes[i]) continue;
                scanningSenses[i].Scan(this);
                nextScanTimes[i] = now + scanningSenses[i].ScanInterval;
            }
        }

        private void TickTracks(float now, float dt) {
            // Iterate a snapshot so event handlers can safely call Forget() without breaking the loop.
            trackBuffer.Clear();
            trackBuffer.AddRange(tracks.Values);
            removeBuffer.Clear();
            float memory = profile.MemorySeconds;

            for (int i = 0; i < trackBuffer.Count; i++) {
                TargetTrack track = trackBuffer[i];
                if (!track.Target) { removeBuffer.Add(track.Target); continue; }

                track.Tick(dt, now, memory);

                bool spottedNow = track.IsPerceiving && track.Score >= profile.AlertThreshold;
                if (!track.Spotted && spottedNow) {
                    track.Spotted = true;
                    TargetSpotted?.Invoke(track.Target);
                }
                else if (track.Spotted && !track.IsPerceiving) {
                    track.Spotted = false;
                    TargetLost?.Invoke(track.Target, track.LastKnownPosition);
                }

                if (track.IsExpired(now, memory)) removeBuffer.Add(track.Target);
            }

            for (int i = 0; i < removeBuffer.Count; i++) tracks.Remove(removeBuffer[i]);
        }

        private void SelectBestTrack() {
            TargetTrack best = null;
            float bestScore = 0f;

            foreach (TargetTrack track in tracks.Values) {
                float score = track.Score;
                if (best == null || score > bestScore ||
                    (Mathf.Approximately(score, bestScore) && track.LastStimTime > best.LastStimTime)) {
                    best = track;
                    bestScore = score;
                }
            }

            BestTarget = best?.Target;
            BestScore = bestScore;
            BestLastKnownPosition = best?.LastKnownPosition ?? Vector3.zero;
            BestPositionConfidence = best?.PositionConfidence ?? 0f;
            IsPerceivingBestTarget = best != null && best.IsPerceiving;
        }

        private void UpdateAwareness() {
            if (BestScore >= profile.HighAlertEnter) latchedAlert = true;
            else if (BestScore < profile.HighAlertExit) latchedAlert = false;

            AwarenessState next = latchedAlert ? AwarenessState.Alert
                : BestScore >= profile.AlertThreshold ? AwarenessState.Suspicious
                : AwarenessState.Unaware;

            if (next == Awareness) return;
            AwarenessState previous = Awareness;
            Awareness = next;
            AwarenessChanged?.Invoke(previous, next);
        }
        #endregion
    }
}