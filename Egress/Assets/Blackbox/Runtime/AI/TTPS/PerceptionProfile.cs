using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.TTPS {
    /// <summary>Designer-facing preset: which senses an agent has and how its awareness behaves.</summary>
    [CreateAssetMenu(menuName = "Blackbox/TTPS/Perception Profile", fileName = "TTPS_Profile")]
    public class PerceptionProfile : ScriptableObject {
        #region Inspector Fields
        [Title("Senses")]
        [SerializeField] private List<SenseConfig> senses = new();

        [Title("Awareness")]
        [SerializeField, Min(0f), Tooltip("Score at which the agent becomes Suspicious.")]
        private float alertThreshold = 25f;
        [SerializeField, Min(0f), Tooltip("Score at which the agent becomes Alert (latched).")]
        private float highAlertEnter = 50f;
        [SerializeField, Min(0f), Tooltip("Alert only drops once the score falls below this (hysteresis).")]
        private float highAlertExit = 35f;

        [Title("Memory")]
        [SerializeField, Min(0f), Tooltip("Minimum seconds a track (and its last known position) is kept after the last stimulus.")]
        private float memorySeconds = 5f;

        [Title("Team")]
        [SerializeField] private bool ignoreSameTeam = true;
        #endregion

        #region Public Properties
        public IReadOnlyList<SenseConfig> Senses => senses;
        public float AlertThreshold => alertThreshold;
        public float HighAlertEnter => highAlertEnter;
        public float HighAlertExit => highAlertExit;
        public float MemorySeconds => memorySeconds;
        public bool IgnoreSameTeam => ignoreSameTeam;
        #endregion

        private void OnValidate() {
            highAlertEnter = Mathf.Max(highAlertEnter, alertThreshold);
            highAlertExit = Mathf.Clamp(highAlertExit, alertThreshold, highAlertEnter);
        }
    }
}