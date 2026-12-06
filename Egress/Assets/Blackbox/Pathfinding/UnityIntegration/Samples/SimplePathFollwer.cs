using System;
using Blackbox.Core.Attributes;
using Blackbox.Pathfinding.Navigation;
using Blackbox.Pathfinding.Requests;
using UnityEngine;

namespace Blackbox.Pathfinding.Samples {
    /// <summary>
    /// Sample movement component: walks a Transform along the Seeker's path at constant speed and can
    /// chase a moving target by repathing. It is deliberately simple - it exists to show how a movement
    /// component consumes a Seeker and a <see cref="PathCursor"/>. Replace it with your own controller
    /// (Rigidbody, CharacterController, NavMesh-style steering...) by reading the same two things.
    /// </summary>
    [RequireComponent(typeof(Seeker))]
    public class SimplePathFollower : MonoBehaviour {
        #region Inspector
        [Title("Target")]
        [Tooltip("Optional. Move this object in the Scene view during Play Mode and the agent follows.")]
        [SerializeField] private Transform target;
        [Tooltip("Minimum seconds between automatic repath requests.")]
        [SerializeField, Min(0f)] private float repathInterval = 0.5f;
        [Tooltip("Only repath when the target has moved further than this since the last request.")]
        [SerializeField, Min(0f)] private float repathDistance = 0.5f;

        [Title("Movement")]
        [SerializeField, Min(0f)] private float speed = 4f;
        [Tooltip("Degrees per second the agent turns to face its movement direction. 0 disables turning.")]
        [SerializeField, Min(0f)] private float turnSpeedDegrees = 540f;
        [Tooltip("A waypoint counts as reached within this distance.")]
        [SerializeField, Min(0.01f)] private float waypointTolerance = 0.1f;
        [Tooltip("Height of this object's pivot above the ground (waypoints are ground positions). 1 suits a default Capsule.")]
        [SerializeField] private float heightOffset = 1f;
        #endregion

        #region Private Fields
        private readonly PathCursor cursor = new PathCursor();
        private Seeker seeker;
        private Vector3 lastRequestedDestination;
        private bool hasRequested;
        private float nextRepathTime;
        private bool paused;
        private bool arrivedRaised;
        #endregion

        #region Public State
        /// <summary>Raised once each time the agent reaches the end of a path.</summary>
        public event Action Arrived;

        public bool HasPath => cursor.HasPath;
        public bool HasArrived => cursor.HasArrived;
        public bool IsPaused => paused;

        /// <summary>Velocity the agent wants this frame (zero when idle, paused or arrived). Custom controllers can read this.</summary>
        public Vector3 DesiredVelocity { get; private set; }

        /// <summary>Distance left along the current path.</summary>
        public float RemainingDistance => cursor.RemainingDistance(GroundPosition);
        #endregion

        #region Unity Lifecycle
        private void Awake() => seeker = GetComponent<Seeker>();

        private void OnEnable() {
            if (!seeker) seeker = GetComponent<Seeker>();
            seeker.PathCompleted += OnPathCompleted;
        }

        private void OnDisable() {
            if (seeker) seeker.PathCompleted -= OnPathCompleted;
        }

        private void Update() {
            DesiredVelocity = Vector3.zero;
            if (paused) return;

            UpdateRepath();
            Move(Time.deltaTime);
        }
        #endregion

        #region Public API
        /// <summary>Walks to a fixed world position and stops following any target.</summary>
        public void SetDestination(Vector3 destination) {
            target = null;
            RequestPath(destination);
        }

        /// <summary>Follows a Transform, repathing as it moves. Pass null to stop repathing (the current path continues).</summary>
        public void SetTarget(Transform newTarget) {
            target = newTarget;
            hasRequested = false;
        }

        /// <summary>Stops moving, forgets the path and cancels any pending request.</summary>
        public void Stop() {
            target = null;
            hasRequested = false;
            if (seeker) seeker.Cancel();
            cursor.Clear();
            DesiredVelocity = Vector3.zero;
        }

        public void Pause() => paused = true;
        public void Resume() => paused = false;

        public void SetAgentSpeed(float newSpeed) {
            speed = newSpeed;
        }

        #endregion

        #region Private API
        private Vector3 GroundPosition => transform.position - Vector3.up * heightOffset;

        private void UpdateRepath() {
            if (!target || !seeker.CanSubmit) return;

            Vector3 destination = target.position;
            if (hasRequested && (destination - lastRequestedDestination).sqrMagnitude <= repathDistance * repathDistance) return;
            if (Time.time < nextRepathTime) return;

            RequestPath(destination);
        }

        private void RequestPath(Vector3 destination) {
            if (!seeker.StartPath(destination)) return;

            lastRequestedDestination = destination;
            hasRequested = true;
            nextRepathTime = Time.time + repathInterval;
        }

        private void OnPathCompleted(PathResult result) {
            if (!result.IsSuccess) {
                cursor.Clear(); // an explicit failure stops the agent; it will retry once the target moves
                return;
            }

            cursor.Reset(result.Waypoints, GroundPosition);
            arrivedRaised = false;
        }

        private void Move(float deltaTime) {
            if (!cursor.HasPath || cursor.HasArrived) return;

            cursor.Advance(GroundPosition, waypointTolerance);
            if (cursor.HasArrived) {
                if (!arrivedRaised) {
                    arrivedRaised = true;
                    Arrived?.Invoke();
                }

                return;
            }

            cursor.TryGetTarget(out Vector3 waypoint);
            Vector3 goal = waypoint + Vector3.up * heightOffset;
            Vector3 toGoal = goal - transform.position;
            float distance = toGoal.magnitude;
            if (distance < 1e-6f) return;

            Vector3 direction = toGoal * (1f / distance);
            DesiredVelocity = direction * speed;
            transform.position += direction * Mathf.Min(speed * deltaTime, distance);

            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            if (turnSpeedDegrees > 0f && flat.sqrMagnitude > 1e-6f) {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat),
                    turnSpeedDegrees * deltaTime);
            }
        }
        #endregion
    }
}