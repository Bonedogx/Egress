using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.TTPS {
    [CreateAssetMenu(menuName = "Blackbox/TTPS/Senses/Hearing", fileName = "TTPS_Hearing")]
    public class HearingSense : SenseConfig {
        #region Inspector Fields
        [Title("Hearing Sense")]
        [SerializeField, Min(0f), Tooltip("Scales every audible range. 0.5 = hard of hearing, 2 = sharp ears.")]
        private float sensitivity = 1f;

        [Title("Channels")]
        [SerializeField] private ChannelSettings movement = ChannelSettings.Create(25f, 1f, 8f, 0.4f, 0.3f);
        [SerializeField] private ChannelSettings loud = ChannelSettings.Create(80f, 0.5f, 18f, 0.6f, 0.5f);
        #endregion

        #region SenseConfig API
        public override bool Handles(StimType type) =>
            type == StimType.AudioMovement || type == StimType.AudioLoud;

        public override bool TryGetChannel(StimType type, out ChannelSettings channel) {
            switch (type) {
                case StimType.AudioMovement: channel = movement; return true;
                case StimType.AudioLoud: channel = loud; return true;
                default: channel = default; return false;
            }
        }

        public override float ComputeGain(PerceptionAgent agent, in Stim stim) {
            if (!TryGetChannel(stim.Type, out ChannelSettings channel)) return 0f;

            // Stim.Radius is the audible distance at loudness 1; louder noises carry further.
            float range = stim.Radius * Mathf.Max(0f, stim.Intensity) * sensitivity;
            if (range <= 0f) return 0f;

            float distance = Vector3.Distance(agent.transform.position, stim.Position);
            if (distance > range) return 0f;
            return channel.Evaluate(distance / range);
        }
        #endregion
    }
}