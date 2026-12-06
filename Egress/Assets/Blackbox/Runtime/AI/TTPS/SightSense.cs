using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.TTPS {
    [CreateAssetMenu(menuName = "Blackbox/TTPS/Senses/Sight", fileName = "TTPS_Sight")]
    public class SightSense : SenseConfig {
        #region Inspector Fields
        [Title("Sight Sense")]
        [SerializeField, Min(0.1f)] private float viewRange = 15f;
        [SerializeField, Range(1f, 360f), Tooltip("Horizontal FOV of the primary (focused) cone.")]
        private float primaryFov = 90f;
        [SerializeField, Range(1f, 360f), Tooltip("Horizontal FOV of the peripheral cone.")]
        private float peripheralFov = 160f;
        [SerializeField, Range(1f, 180f), Tooltip("Total vertical FOV (pitch), independent of the horizontal cones.")]
        private float verticalFov = 90f;

        [InfoBox("Use a dedicated 'blocks vision' mask. Including other enemies or props will make them hide targets.")]
        [SerializeField] private LayerMask obstructionMask = ~0;

        [SerializeField, Min(0f), Tooltip("Seconds between scans. 0 = every frame.")]
        private float scanInterval = 0.1f;

        [Title("Channels")]
        [SerializeField] private ChannelSettings primary = ChannelSettings.Create(100f, 2f, 40f, 1f);
        [SerializeField] private ChannelSettings peripheral = ChannelSettings.Create(40f, 4f, 40f, 0.8f);
        #endregion

        #region SenseConfig API
        public override bool ScansActively => true;
        public override float ScanInterval => scanInterval;
        public float ViewRange => viewRange;

        public override bool Handles(StimType type) =>
            type == StimType.VisualPrimary || type == StimType.VisualPeripheral;

        public override bool TryGetChannel(StimType type, out ChannelSettings channel) {
            switch (type) {
                case StimType.VisualPrimary: channel = primary; return true;
                case StimType.VisualPeripheral: channel = peripheral; return true;
                default: channel = default; return false;
            }
        }

        public override float ComputeGain(PerceptionAgent agent, in Stim stim) {
            if (!TryGetChannel(stim.Type, out ChannelSettings channel)) return 0f;
            float distance = Vector3.Distance(agent.transform.position, stim.Position);
            if (distance > viewRange) return 0f;
            return stim.Intensity * channel.Evaluate(distance / viewRange);
        }

        public override void Scan(PerceptionAgent agent) {
            Vector3 eye = agent.EyePosition;
            Vector3 flatForward = FlatForward(agent);
            float rangeSqr = viewRange * viewRange;
            var targets = PerceptionTarget.All;

            for (int i = 0; i < targets.Count; i++) {
                PerceptionTarget target = targets[i];
                if (!agent.CanPerceive(target)) continue;

                Vector3 to = target.AimPoint - eye;
                if (to.sqrMagnitude > rangeSqr) continue; // cheap reject before any trig or raycast

                Vector3 flat = new Vector3(to.x, 0f, to.z);
                float flatLength = flat.magnitude;
                float pitch = Mathf.Atan2(to.y, flatLength) * Mathf.Rad2Deg;
                if (Mathf.Abs(pitch) > verticalFov * 0.5f) continue;

                float yaw = flatLength < 1e-4f ? 0f : Vector3.Angle(flatForward, flat);
                StimType type;
                if (yaw <= primaryFov * 0.5f) type = StimType.VisualPrimary;
                else if (yaw <= peripheralFov * 0.5f) type = StimType.VisualPeripheral;
                else continue;

                float visibility = ComputeVisibility(eye, target);
                float intensity = visibility * target.Visibility;
                if (intensity <= 0f) continue;

                PerceptionHub.EmitTo(agent,
                    new Stim(type, target.transform, target.transform.position, viewRange, intensity, target.TeamId));
            }
        }

        public override void DrawGizmos(PerceptionAgent agent) {
            Vector3 origin = agent.EyePosition;
            Vector3 forward = FlatForward(agent);
            DrawCone(origin, forward, peripheralFov, new Color(1f, 0.9f, 0.3f, 0.6f));
            DrawCone(origin, forward, primaryFov, new Color(0.35f, 1f, 0.55f, 0.9f));
        }
        #endregion

        #region Private API
        private static Vector3 FlatForward(PerceptionAgent agent) {
            Vector3 forward = Vector3.ProjectOnPlane(agent.EyeForward, Vector3.up);
            if (forward.sqrMagnitude < 1e-6f) forward = agent.transform.forward;
            return forward.normalized;
        }

        /// <summary>Fraction (0-1) of the target's detection points with a clear line of sight.</summary>
        private float ComputeVisibility(Vector3 eye, PerceptionTarget target) {
            int count = target.DetectionPointCount;
            int visible = 0;

            for (int i = 0; i < count; i++) {
                Vector3 to = target.GetDetectionPoint(i) - eye;
                float distance = to.magnitude;
                if (distance < 0.001f) { visible++; continue; }

                if (!Physics.Raycast(eye, to / distance, out RaycastHit hit, distance, obstructionMask,
                        QueryTriggerInteraction.Ignore) ||
                    hit.transform == target.transform || hit.transform.IsChildOf(target.transform)) {
                    visible++;
                }
            }

            return (float)visible / count;
        }

        private void DrawCone(Vector3 origin, Vector3 forward, float fov, Color color) {
            Gizmos.color = color;
            const int segments = 24;
            float half = fov * 0.5f;

            Vector3 previous = origin + Quaternion.AngleAxis(-half, Vector3.up) * forward * viewRange;
            Gizmos.DrawLine(origin, previous);

            for (int i = 1; i <= segments; i++) {
                float angle = -half + fov * i / segments;
                Vector3 point = origin + Quaternion.AngleAxis(angle, Vector3.up) * forward * viewRange;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }

            Gizmos.DrawLine(origin, previous);
        }
        #endregion
    }
}