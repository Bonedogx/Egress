using System;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Pathfinding.Integration;
using Blackbox.Pathfinding.Requests;
using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>
    /// Navigation brain for one agent: owns the destination, asks its <see cref="Seeker"/> for paths, decides when
    /// to repath, and publishes what a mover needs (desired velocity, remaining distance, state). It never moves
    /// anything. A mover (or your own controller) reads <see cref="DesiredVelocity"/>, applies it, and reports the
    /// resulting velocity back with <see cref="ReportVelocity"/>.
    /// </summary>
    /// <remarks>
    /// Waypoints are ground positions; <c>Height Offset</c> is how far this object's pivot sits above the ground
    /// (for example 1 for a default Capsule). Arrival means the remaining path length is within the stopping
    /// distance. While a repath is pending the agent keeps following its old path. Runs after the
    /// <see cref="PathfindingSystem"/> and before default-order movers.
    /// </remarks>
    [RequireComponent(typeof(Seeker))]
    [DefaultExecutionOrder(-20)]
    public class NavigationAgent : MonoBehaviour {
        #region Inspector
        [Title("Destination")]
        [Tooltip("Optional. When set, the agent follows this Transform and repaths as it moves.")]
        [SerializeField] private Transform target;

        [Title("Motion")]
        [Tooltip("Top speed in m/s.")]
        [SerializeField, Min(0.01f)] private float maxSpeed = 4f;
        [Tooltip("Speed-up limit in m/s².")]
        [SerializeField, Min(0.01f)] private float acceleration = 8f;
        [Tooltip("Braking limit in m/s². Also decides how early the agent starts slowing for the destination.")]
        [SerializeField, Min(0.01f)] private float deceleration = 8f;
        [Tooltip("Arrived once the remaining path length is at most this many metres.")]
        [SerializeField, Min(0.01f)] private float stoppingDistance = 0.2f;
        [Tooltip("A waypoint counts as reached within this distance (grows with speed so fast agents cannot skip it).")]
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.2f;
        [Tooltip("Height of this object's pivot above the ground. Waypoints are ground positions.")]
        [SerializeField] private float heightOffset;

        [Title("Repathing")]
        [Tooltip("Minimum seconds between path requests.")]
        [SerializeField, Min(0f)] private float minRepathInterval = 0.5f;
        [Tooltip("The destination must move further than this to trigger a repath.")]
        [SerializeField, Min(0f)] private float repathDistance = 0.5f;
        [Tooltip("Also repath this often while following. 0 = off.")]
        [SerializeField, Min(0f)] private float periodicRepathInterval;
        [Tooltip("Repath when the graph is rescanned or replaced.")]
        [SerializeField] private bool repathOnGraphChange = true;

        [Title("Teleport")]
        [Tooltip("If the object moves further than this in one frame it is treated as a teleport and repathed. 0 = off.")]
        [SerializeField, Min(0f)] private float autoDetectTeleportDistance;
        #endregion

        #region Private Fields
        private readonly PathCursor cursor = new PathCursor();
        private readonly NavigationStateTracker tracker = new NavigationStateTracker();
        private Seeker seeker;
        private SteeringSettings steeringSettings = SteeringSettings.Default;
        private RepathSettings repathSettings = RepathSettings.Default;
        private SteeringOutput steering;
        private Vector3 destination;
        private Vector3 lastRequestedDestination;
        private Vector3 lastPosition;
        private Vector3 actualVelocity;
        private float lastRequestTime = float.NegativeInfinity;
        private int lastGraphVersion = -1;
        private bool needsInitialRequest;
        private bool forceRepath;
        private bool paused;
        #endregion

        #region Public State
        public NavigationState State => tracker.State;
        public bool HasDestination => tracker.HasDestination;
        public Vector3 Destination => destination;

        /// <summary>Why the last request failed; Success when it did not.</summary>
        public PathStatus FailureStatus => tracker.FailureStatus;

        public bool HasPath => cursor.HasPath;
        public bool ReachedDestination => tracker.State == NavigationState.Arrived;

        /// <summary>True while a path request is queued. The agent keeps following its old path meanwhile.</summary>
        public bool PathPending => seeker != null && seeker.IsCalculating;

        public bool IsPaused => paused;

        /// <summary>Velocity the agent wants this frame: towards the next waypoint at the braking-limited speed. Zero when idle, paused or arrived.</summary>
        public Vector3 DesiredVelocity => steering.DesiredVelocity;

        public float DesiredSpeed => steering.DesiredSpeed;

        /// <summary>Unit vector of <see cref="DesiredVelocity"/> (zero when there is none).</summary>
        public Vector3 DesiredDirection => steering.DesiredSpeed > 1e-6f ? steering.DesiredVelocity * (1f / steering.DesiredSpeed) : Vector3.zero;

        /// <summary>Path length left to travel.</summary>
        public float RemainingDistance => steering.RemainingDistance;

        public bool HasSteeringTarget => steering.HasSteeringTarget;

        /// <summary>The waypoint currently being approached.</summary>
        public Vector3 SteeringTarget => steering.SteeringTarget;

        /// <summary>The last path result delivered by the seeker (success or failure), or null.</summary>
        public PathResult CurrentPath => seeker != null ? seeker.CurrentPath : null;

        /// <summary>Motion limits in effect (from the inspector values).</summary>
        public SteeringSettings Settings => steeringSettings;

        /// <summary>The velocity the mover last reported.</summary>
        public Vector3 ActualVelocity => actualVelocity;

        /// <summary>Raised once each time the agent arrives.</summary>
        public event Action Arrived;

        /// <summary>Raised when a path request fails, with the reason.</summary>
        public event Action<PathStatus> PathFailed;

        /// <summary>Raised with (old, new) when the state changes.</summary>
        public event Action<NavigationState, NavigationState> StateChanged;

        /// <summary>Raised with the new position after a teleport (explicit, notified or auto-detected). Movers use it to reset their own state.</summary>
        public event Action<Vector3> Teleported;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            seeker = GetComponent<Seeker>();
            RefreshSettings();
            lastPosition = transform.position;
        }

        private void OnEnable() {
            if (!seeker) seeker = GetComponent<Seeker>();
            seeker.PathCompleted += OnPathCompleted;
            tracker.Changed += OnTrackerChanged;
        }

        private void OnDisable() {
            if (seeker) seeker.PathCompleted -= OnPathCompleted;
            tracker.Changed -= OnTrackerChanged;
        }

        private void OnValidate() => RefreshSettings();

        private void Update() {
            DetectTeleport();
            if (target) destination = target.position;
            if (!paused) RequestPathIfNeeded();
            UpdateSteering(Time.deltaTime);
            lastPosition = transform.position;
        }
        #endregion

        #region Public API
        /// <summary>Starts navigating to a fixed world position (clears any followed target and the current path).</summary>
        public void SetDestination(Vector3 position) {
            if (!IsFinite(position)) {
                CustomLogger.LogError(true, $"NavigationAgent on '{name}': destination {position} is not finite.");
                return;
            }

            target = null;
            BeginDestination(position);
        }

        /// <summary>Follows a Transform, repathing as it moves. Null clears the destination.</summary>
        public void SetTarget(Transform newTarget) {
            if (!newTarget) {
                ClearDestination();
                return;
            }

            target = newTarget;
            BeginDestination(newTarget.position);
        }

        /// <summary>Forgets the destination and path and cancels any pending request.</summary>
        public void ClearDestination() {
            target = null;
            needsInitialRequest = false;
            forceRepath = false;
            if (seeker) seeker.Cancel();
            cursor.Clear();
            steering = SteeringOutput.None;
            tracker.DestinationCleared();
        }

        /// <summary>Same as <see cref="ClearDestination"/>.</summary>
        public void Stop() => ClearDestination();

        /// <summary>Freezes output at zero velocity; keeps the destination and path. Pending results are still received.</summary>
        public void Pause() => paused = true;

        /// <summary>Continues after <see cref="Pause"/> without losing the path.</summary>
        public void Resume() => paused = false;

        /// <summary>
        /// Moves this object to <paramref name="position"/> and repaths to the current destination from there.
        /// Movers are told through <see cref="Teleported"/> so they can reset their own state (for example a Rigidbody).
        /// </summary>
        public void Teleport(Vector3 position) {
            if (!IsFinite(position)) {
                CustomLogger.LogError(true, $"NavigationAgent on '{name}': teleport position {position} is not finite.");
                return;
            }

            transform.position = position;
            NotifyTeleported();
        }

        /// <summary>Call after moving this object yourself: drops the stale path and repaths from the new position.</summary>
        public void NotifyTeleported() {
            actualVelocity = Vector3.zero;
            steering = SteeringOutput.None;
            cursor.Clear();
            lastPosition = transform.position;

            if (tracker.HasDestination) {
                if (seeker) seeker.Cancel(); // an in-flight request starts from the old position
                forceRepath = true;
            }

            tracker.Teleported();
            Teleported?.Invoke(transform.position);
        }

        /// <summary>Movers call this every frame with the velocity they actually applied. Used to size the waypoint tolerance.</summary>
        public void ReportVelocity(Vector3 velocity) => actualVelocity = velocity;

        /// <summary>Re-reads the inspector values (call after changing them from code).</summary>
        public void RefreshSettings() {
            steeringSettings = new SteeringSettings(
                Mathf.Max(0.01f, maxSpeed), Mathf.Max(0.01f, acceleration), Mathf.Max(0.01f, deceleration),
                Mathf.Max(0.01f, stoppingDistance), Mathf.Max(0.01f, waypointTolerance));
            repathSettings = new RepathSettings(Mathf.Max(0f, minRepathInterval), Mathf.Max(0f, repathDistance),
                Mathf.Max(0f, periodicRepathInterval), repathOnGraphChange);
        }
        #endregion

        #region Private API
        private Vector3 GroundPosition => transform.position - Vector3.up * heightOffset;

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        private void BeginDestination(Vector3 position) {
            destination = position;
            needsInitialRequest = true;
            forceRepath = false;
            cursor.Clear();
            steering = SteeringOutput.None;
            tracker.DestinationSet();
        }

        private void DetectTeleport() {
            if (autoDetectTeleportDistance <= 0f) return;
            if ((transform.position - lastPosition).sqrMagnitude > autoDetectTeleportDistance * autoDetectTeleportDistance)
                NotifyTeleported();
        }

        private void RequestPathIfNeeded() {
            if (!tracker.HasDestination || !seeker.CanSubmit) return;

            PathfindingSystem system = seeker.ActiveSystem;
            var context = new RepathContext(
                hasDestination: true,
                state: tracker.State,
                requestPending: seeker.IsCalculating,
                needsInitialRequest: needsInitialRequest,
                forceRepath: forceRepath,
                graphChanged: lastGraphVersion != system.GraphVersion,
                now: Time.time,
                lastRequestTime: lastRequestTime,
                destination: destination,
                lastRequestedDestination: lastRequestedDestination);

            if (RepathPolicy.Decide(repathSettings, context) == RepathReason.None) return;
            if (!seeker.StartPath(GroundPosition, destination)) return;

            lastRequestTime = Time.time;
            lastRequestedDestination = destination;
            lastGraphVersion = system.GraphVersion;
            needsInitialRequest = false;
            forceRepath = false;
        }

        private void OnPathCompleted(PathResult result) {
            if (!tracker.HasDestination) return;

            if (result.IsSuccess) {
                cursor.Reset(result.Waypoints, GroundPosition);
                tracker.PathSucceeded();
                return;
            }

            cursor.Clear(); // an explicit failure stops the agent; it retries once the target moves or the graph changes
            tracker.PathFailed(result.Status);
            PathFailed?.Invoke(result.Status);
        }

        private void OnTrackerChanged(NavigationState previous, NavigationState next) {
            StateChanged?.Invoke(previous, next);
            if (next == NavigationState.Arrived) Arrived?.Invoke();
        }

        private void UpdateSteering(float deltaTime) {
            if (!cursor.HasPath) {
                steering = SteeringOutput.None;
                return;
            }

            if (paused) {
                steering = new SteeringOutput(true, tracker.State == NavigationState.Arrived, Vector3.zero, 0f,
                    cursor.RemainingDistance(GroundPosition), steering.HasSteeringTarget, steering.SteeringTarget);
                return;
            }

            steering = PathSteering.Evaluate(steeringSettings, cursor, GroundPosition, actualVelocity, deltaTime);
            if (steering.ReachedDestination) tracker.DestinationReached();
        }
        #endregion
    }
}