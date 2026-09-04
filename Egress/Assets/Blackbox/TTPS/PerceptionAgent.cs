using System.Collections.Generic;
using Blackbox.Attributes;
using UnityEngine;

namespace Blackbox.TTPS {
    public class PerceptionAgent : MonoBehaviour {
        #region Inspector
        [Title("Settings")]
        [Header("Sight")]
        [LabelText("View Range Of Agent")]
        [SerializeField] private float viewRange = 15f;
        
        [LabelText("Primary FOV Range of Agent")]
        [SerializeField] private float primaryFov = 90f;
        
        [LabelText("Peripheral FOV Range of Agent")]
        [SerializeField] private float peripheralFov = 160f;
        
        [LabelText("Layer Mask Of Obstruction")]
        [SerializeField] private LayerMask obstructionMask = ~0;
        
        [Header("Awareness")] 
        [LabelText("Alert Thresholding Setting")]
        [SerializeField] private float alertThreshold = 25f;
        
        [LabelText("High Alert Exit Setting")]
        [SerializeField] private float highAlertEnter = 50f;
        [LabelText("High Alert Exit Setting")]
        [SerializeField] private float highAlertExit = 35f;
        [LabelText("Turn Speed")]
        [SerializeField] private float turnSpeed = 4f;
        
        #endregion

        #region Public Fields
        // Read-only snapshot of this frame's highest-scoring target track, written in React().
        // Other systems (Utility AI Considerations/Actions, Behavior Tree strategies) read
        // these instead of touching `tracks` / `active` directly - keeps PerceptionAgent
        // decoupled from anything that consumes it.
        public Transform BestTarget { get; private set; }
        public float BestScore { get; private set; }
        public Vector3 BestLastKnownPosition { get; private set; }
        public bool IsPerceivingBestTarget { get; private set; }
        public bool IsHighAlert => latchedHighAlert;
        #endregion
        
        #region Private Fields
        private readonly Dictionary<Transform, TargetTrack> tracks = new();
        private readonly Dictionary<Transform, HashSet<StimType>> active = new();
        private static readonly StimType[] allTypes = { StimType.VisualPrimary, StimType.VisualPeripheral, StimType.AudioMovement, StimType.AudioLoud };
        private bool latchedHighAlert;
        private Renderer rend;
        private Material mat;
        private static readonly Color idle = new(0.2f, 0.8f, 0.3f), 
            Suspicious = new(1f, 0.85f, 0.1f), 
            Alert = new(1f, 0.2f, 0.15f);
        
        #endregion
        
        #region Unity Lifecycle
        void Awake() {
            rend = GetComponent<Renderer>();
            if (rend) mat = rend.material;
        }
        
        void OnEnable() => PerceptionHub.Register(this);
        void OnDisable() => PerceptionHub.UnRegister(this);
        
        private void LateUpdate() {
            ScanSight();
            TickTracks();
            React();
            active.Clear();
        }
        #endregion
        
        #region Private API

        private void React() {
            TargetTrack best = null;
            Transform bestTarget = null;

            foreach (var pair in tracks) {
                if (best == null || pair.Value.Score > best.Score) {
                    best = pair.Value;
                    bestTarget = pair.Key;
                }
            }
            
            var score = best != null ? best.Score : 0f;
            var isPerceiving = bestTarget && active.TryGetValue(bestTarget, out var set) && set.Count > 0;

            // Snapshot for external systems (Utility AI / Behaviour Tree).
            BestTarget = bestTarget;
            BestScore = score;
            BestLastKnownPosition = best?.LastKnownPosition ?? Vector3.zero;
            IsPerceivingBestTarget = isPerceiving;

            if (best != null && score >= alertThreshold && isPerceiving) {
                var dir = best.LastKnownPosition - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
            }
            
            if (score >= highAlertEnter) latchedHighAlert = true;
            else if (score < highAlertExit || score <= 0f) latchedHighAlert = false;
            
            if (mat) mat.color = latchedHighAlert ? Alert : score >= alertThreshold ? Suspicious : idle;
        }

        private void TickTracks() {
            var remove = new List<Transform>();

            foreach (var pair in tracks) {
                foreach (var t in allTypes)
                    pair.Value.Tick(t, active.TryGetValue(pair.Key, out var set) && set.Contains(t), Time.deltaTime);
                
                if (pair.Value.Score <= 0f) remove.Add(pair.Key);
            }
            
            foreach (var t in remove) tracks.Remove(t);
        }

        private void ScanSight() {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (!player) return;
            
            var target = player.transform;
            var eye = transform.position + Vector3.up;
            var to = target.position + Vector3.up - eye;
            var dist = to.magnitude;
            if (dist > viewRange) return;
            
            var angle = Vector3.Angle(transform.forward, to);
            StimType? type = null;
            if (angle <= primaryFov * 0.5f) type = StimType.VisualPrimary;
            else if (angle <= peripheralFov * 0.5f) type = StimType.VisualPeripheral;
            
            if (type == null || !HasLineOfSight(eye, to.normalized, dist, target)) return;
            
            PerceptionHub.Emit(new Stim(type.Value, target, target.position, viewRange), transform);
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 direction, float distance, Transform target) {
            if (!Physics.Raycast(origin, direction, out var hit, distance, obstructionMask)) return true;
            return hit.transform == target || hit.transform.IsChildOf(target);
        }

        public void Receive(Stim stim, Transform observer = null) {
            if (stim.Type == StimType.VisualPrimary || stim.Type == StimType.VisualPeripheral) {
                if (observer != transform) return;
            }
            
            if (!stim.Source || Vector3.Distance(transform.position, stim.Position) > RangeFor(stim)) return;

            if (!tracks.TryGetValue(stim.Source, out var track)) {
                track = new TargetTrack { Target = stim.Source };
                tracks[stim.Source] = track;
            }
            
            var config = ConfigFor(stim.Type);
            track.Feed(stim.Type, config.peak, config.attack, config.release, stim.Position);

            if (!active.TryGetValue(stim.Source, out var set)) {
                set = new HashSet<StimType>();
                active[stim.Source] = set;
            }
            
            set.Add(stim.Type);
        }
        
        private float RangeFor(Stim s) => s.Type == StimType.AudioMovement || s.Type == StimType.AudioLoud ? s.Radius : viewRange;

        (float peak, float attack, float release) ConfigFor(StimType t) {
            return t switch {
                StimType.VisualPrimary => (100f, 2f, 40f),
                StimType.VisualPeripheral => (40f, 4f, 40f),
                StimType.AudioMovement => (25f, 1f, 8f),
                _ => (80f, 0.5f, 18f)
            };
        }
        #endregion
        
    }
}