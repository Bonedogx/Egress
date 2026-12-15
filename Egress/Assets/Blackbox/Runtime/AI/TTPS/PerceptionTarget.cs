using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Blackbox.Runtime.AI.TTPS {
    /// <summary>
    /// Put this on anything that can be perceived (player, NPCs, decoys). Replaces the old
    /// "find the Player tag" lookup, and carries team, stealth and noise data.
    /// </summary>
    [AddComponentMenu("Blackbox/TTPS/ Perception Target")]
    public class PerceptionTarget : MonoBehaviour {
        #region Inspector Fields
        [Title("Perception Target")]
        [SerializeField] private int teamId;
        [SerializeField, Min(0f)] private float baseVisibility = 1f;
        [SerializeField, Min(0f)] private float baseNoise = 1f;
        [SerializeField, Tooltip("Local-space points tested for line of sight (feet, torso, head). Empty = one point above the pivot.")]
        private Vector3[] detectionOffsets = { new(0f, 0.2f, 0f), new(0f, 1f, 0f), new(0f, 1.7f, 0f) };
        #endregion

        #region Static Registry
        [AutoStaticsCleanup]
        private static readonly List<PerceptionTarget> all = new();
        [AutoStaticsCleanup]
        public static IReadOnlyList<PerceptionTarget> All => all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();
        #endregion

        #region Public Properties
        public int TeamId => teamId;

        /// <summary>Runtime stealth modifier: crouching ~0.5, hidden in shadow ~0.3, sprinting 1+.</summary>
        public float StealthMultiplier { get; set; } = 1f;

        /// <summary>Runtime noise modifier for <see cref="EmitNoise"/>.</summary>
        public float NoiseMultiplier { get; set; } = 1f;

        public float Visibility => baseVisibility * Mathf.Max(0f, StealthMultiplier);

        public int DetectionPointCount => detectionOffsets != null && detectionOffsets.Length > 0 ? detectionOffsets.Length : 1;
        public Vector3 AimPoint => GetDetectionPoint(DetectionPointCount / 2);
        #endregion

        #region Unity Lifecycle
        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void OnDrawGizmosSelected() {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < DetectionPointCount; i++) Gizmos.DrawWireSphere(GetDetectionPoint(i), 0.08f);
        }
        #endregion

        #region Public API
        public Vector3 GetDetectionPoint(int index) {
            if (detectionOffsets == null || detectionOffsets.Length == 0) return transform.position + Vector3.up;
            return transform.TransformPoint(detectionOffsets[index]);
        }

        /// <summary>
        /// Emits a sound from this target. Radius = audible distance at loudness 1.
        /// Call from footsteps, landings, gunshots (e.g. loud: true).
        /// </summary>
        public void EmitNoise(float radius, float loudness = 1f, bool loud = false) {
            float intensity = loudness * baseNoise * Mathf.Max(0f, NoiseMultiplier);
            if (radius <= 0f || intensity <= 0f) return;

            PerceptionHub.Emit(new Stim(loud ? StimType.AudioLoud : StimType.AudioMovement,
                transform, transform.position, radius, intensity, teamId));
        }
        #endregion
    }
}