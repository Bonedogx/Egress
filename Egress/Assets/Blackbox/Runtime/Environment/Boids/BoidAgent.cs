using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Core.Extensions;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Blackbox.Runtime.Environment.Boids {
    [DisallowMultipleComponent]
    [AddComponentMenu("Blackbox/Environment/BoidAgent")]
    public class BoidAgent : MonoBehaviour {
        #region Inspector Fields
        [Title("Settings")]
        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float maxSpeed = 7f;
        [SerializeField, Min(0.1f)] private float accelerationForce = 18f;
        [SerializeField, Min(0.1f)] private float rotationSharpness = 10f;

        [Header("Behavior Distances")]
        [SerializeField, Min(0.1f)] private float separationDistance = 1.5f;
        [SerializeField, Min(0.1f)] private float alignmentDistance = 3.5f;
        [SerializeField, Min(0.1f)] private float cohesionDistance = 4.5f;

        [Header("Behavior Weights")]
        [SerializeField, Min(0f)] private float separationWeight = 1.6f;
        [SerializeField, Min(0f)] private float alignmentWeight = 1f;
        [SerializeField, Min(0f)] private float cohesionWeight = 1.2f;
        [SerializeField, Min(0f)] private float boundsWeight = 2.5f;
        [SerializeField, Min(0f)] private float obstacleWeight = 3f;

        [Header("Neighbor Query")]
        [SerializeField] private LayerMask neighborMask = ~0;
        [SerializeField, Min(8)] private int maxNeighborColliders = 128;

        [Header("Obstacle Avoidance")]
        [SerializeField] private bool avoidObstacles = true;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField, Min(0.1f)] private float obstacleProbeRadius = 0.45f;
        [SerializeField, Min(0.5f)] private float obstacleLookAhead = 3.5f;
        [SerializeField, Min(0.1f)] private float floorClearance = 0.8f;

        [Header("Vertical Constraint")]
        [SerializeField] private bool constrainY;
        [SerializeField, ShowIf(nameof(constrainY))] private float constrainedY = 4f;
        #endregion

        #region Private Fields
        private Rigidbody rb;
        private readonly List<BoidAgent> neighbors = new(32);
        private Collider[] neighborHits;

        private Vector3 boundsCenter;
        private float boundsRadius = 25f;
        private bool useBounds = true;
        private bool managedBySpawner;

        private float separationDistanceSqr;
        private float alignmentDistanceSqr;
        private float cohesionDistanceSqr;
        private float neighborScanRadius;
        #endregion

        #region Public Properties
        public Vector3 Velocity => rb ? rb.linearVelocity : Vector3.zero;
        public float NeighborScanRadius => Mathf.Max(separationDistance, Mathf.Max(alignmentDistance, cohesionDistance));
        #endregion

        #region Unity Lifecycles
        protected void Awake() {
            rb = gameObject.GetOrAdd<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearDamping = 0.2f;

            neighborHits = new Collider[Mathf.Max(8, maxNeighborColliders)];
            CacheBehaviorDistances();
        }

        protected void Start() {
            if (rb.linearVelocity.sqrMagnitude < 0.01f)
                rb.linearVelocity = Random.onUnitSphere * maxSpeed;

            if (!constrainY) return;

            var position = transform.position;
            position.y = constrainedY;
            transform.position = position;
            rb.position = position;
        }

        protected void FixedUpdate() {
            // A spawner-managed boid is simulated centrally. Standalone agents retain
            // the original local simulation as a fallback.
            if (managedBySpawner) return;

            FindNeighbors();

            var steering =
                ComputeSeparation() * separationWeight +
                ComputeAlignment() * alignmentWeight +
                ComputeCohesion() * cohesionWeight +
                ComputeBoundsSteer() * boundsWeight +
                ComputeObstacleAvoidance() * obstacleWeight;

            if (steering.sqrMagnitude < 0.0001f)
                steering = transform.forward;

            var acceleration = steering.normalized * accelerationForce;
            var nextVelocity = rb.linearVelocity + acceleration * Time.fixedDeltaTime;
            if (constrainY) nextVelocity.y = 0f;
            rb.linearVelocity = Vector3.ClampMagnitude(nextVelocity, maxSpeed);

            RotateTowardVelocity(rb.linearVelocity, Time.fixedDeltaTime);
        }
        #endregion

        #region Public API
        public void ConfigureBounds(Vector3 center, float radius, bool enabled = true) {
            boundsCenter = center;
            boundsRadius = Mathf.Max(0.5f, radius);
            useBounds = enabled;
        }

        public void ConfigureSpeed(float speed) => maxSpeed = Mathf.Max(0.1f, speed);

        public void ConfigureVerticalConstraint(bool enabled, float yValue) {
            constrainY = enabled;
            constrainedY = yValue;
        }

        /// <summary>Marks this agent as being updated by a central BoidSpawner.</summary>
        public void SetManagedBySpawner(bool managed) => managedBySpawner = managed;

        /// <summary>
        /// Captures all data needed by the simulation. This method must run on the
        /// main thread because it reads Unity objects and performs physics queries.
        /// </summary>
        public BoidSimulationInput CaptureSimulationInput() {
            var obstacleAvoidance = ComputeObstacleAvoidance();
            var position = transform.position;
            var velocity = Velocity;
            var forward = transform.forward;

            return new BoidSimulationInput {
                Position = new float3(position.x, position.y, position.z),
                Velocity = new float3(velocity.x, velocity.y, velocity.z),
                Forward = new float3(forward.x, forward.y, forward.z),
                ObstacleAvoidance = new float3(obstacleAvoidance.x, obstacleAvoidance.y, obstacleAvoidance.z),
                BoundsCenter = new float3(boundsCenter.x, boundsCenter.y, boundsCenter.z),

                MaxSpeed = maxSpeed,
                AccelerationForce = accelerationForce,
                SeparationDistanceSqr = separationDistanceSqr,
                AlignmentDistanceSqr = alignmentDistanceSqr,
                CohesionDistanceSqr = cohesionDistanceSqr,
                NeighborScanRadius = NeighborScanRadius,
                SeparationWeight = separationWeight,
                AlignmentWeight = alignmentWeight,
                CohesionWeight = cohesionWeight,
                BoundsWeight = boundsWeight,
                ObstacleWeight = obstacleWeight,
                BoundsRadius = boundsRadius,

                NeighborMask = neighborMask.value,
                Layer = gameObject.layer,
                UseBounds = useBounds,
                ConstrainY = constrainY
            };
        }

        /// <summary>Applies a velocity calculated by the central simulation.</summary>
        public void ApplySimulationVelocity(float3 nextVelocity, float deltaTime) {
            if (!rb) return;

            rb.linearVelocity = new Vector3(nextVelocity.x, nextVelocity.y, nextVelocity.z);
            RotateTowardVelocity(rb.linearVelocity, deltaTime);
        }

        /// <summary>Resets transient physics state when this boid returns to the pool.</summary>
        public void PrepareForPool() {
            if (!rb) return;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
        }

        /// <summary>Places and initializes a pooled boid before it joins the active flock.</summary>
        public void PrepareForSpawn(Vector3 spawnPosition) {
            if (!rb) rb = GetComponent<Rigidbody>();
            if (!rb) rb = gameObject.AddComponent<Rigidbody>();

            if (constrainY)
                spawnPosition.y = constrainedY;

            var direction = Random.onUnitSphere;
            if (constrainY) {
                direction = Vector3.ProjectOnPlane(direction, Vector3.up);
                if (direction.sqrMagnitude < 0.0001f)
                    direction = Vector3.forward;
            }

            direction.Normalize();
            var planarDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
            var spawnRotation = planarDirection.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(planarDirection.normalized, Vector3.up)
                : Quaternion.identity;

            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            rb.position = spawnPosition;
            rb.rotation = spawnRotation;
            rb.linearVelocity = direction * maxSpeed;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
        }
        #endregion

        #region Private API
        private void CacheBehaviorDistances() {
            separationDistanceSqr = separationDistance * separationDistance;
            alignmentDistanceSqr = alignmentDistance * alignmentDistance;
            cohesionDistanceSqr = cohesionDistance * cohesionDistance;
            neighborScanRadius = NeighborScanRadius;
        }

        private void RotateTowardVelocity(Vector3 velocity, float deltaTime) {
            if (velocity.sqrMagnitude <= 0.01f) return;

            var lookDirection = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (lookDirection.sqrMagnitude <= 0.0001f) return;

            var targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSharpness * deltaTime
            );
        }

        private void FindNeighbors() {
            neighbors.Clear();
            var hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                neighborScanRadius,
                neighborHits,
                neighborMask,
                QueryTriggerInteraction.Collide
            );

            for (var i = 0; i < hitCount; i++) {
                var hit = neighborHits[i];
                if (!hit) continue;

                var other = hit.attachedRigidbody
                    ? hit.attachedRigidbody.GetComponent<BoidAgent>()
                    : hit.GetComponent<BoidAgent>();
                if (!other || other == this) continue;

                neighbors.Add(other);
            }
        }

        private Vector3 ComputeSeparation() {
            var force = Vector3.zero;
            var count = 0;
            var position = transform.position;

            for (var i = 0; i < neighbors.Count; i++) {
                var toOther = position - neighbors[i].transform.position;
                var sqrDistance = toOther.sqrMagnitude;
                if (sqrDistance > separationDistanceSqr || sqrDistance < 0.0001f) continue;

                force += toOther / sqrDistance;
                count++;
            }

            return count > 0 ? force / count : Vector3.zero;
        }

        private Vector3 ComputeAlignment() {
            var averageVelocity = Vector3.zero;
            var count = 0;
            var position = transform.position;

            for (var i = 0; i < neighbors.Count; i++) {
                var offset = neighbors[i].transform.position - position;
                if (offset.sqrMagnitude > alignmentDistanceSqr) continue;

                averageVelocity += neighbors[i].Velocity;
                count++;
            }

            return count > 0 ? (averageVelocity / count).normalized : transform.forward;
        }

        private Vector3 ComputeCohesion() {
            var center = Vector3.zero;
            var count = 0;
            var position = transform.position;

            for (var i = 0; i < neighbors.Count; i++) {
                var otherPosition = neighbors[i].transform.position;
                if ((otherPosition - position).sqrMagnitude > cohesionDistanceSqr) continue;

                center += otherPosition;
                count++;
            }

            return count > 0 ? (center / count - position).normalized : Vector3.zero;
        }

        private Vector3 ComputeBoundsSteer() {
            if (!useBounds) return Vector3.zero;

            var offset = transform.position - boundsCenter;
            var distance = offset.magnitude;
            var innerRadius = boundsRadius * 0.85f;
            if (distance <= innerRadius) return Vector3.zero;

            var strength = Mathf.InverseLerp(innerRadius, boundsRadius, distance);
            return (boundsCenter - transform.position).normalized * strength;
        }

        private Vector3 ComputeObstacleAvoidance() {
            if (!avoidObstacles) return Vector3.zero;

            var velocity = rb.linearVelocity;
            if (velocity.sqrMagnitude < 0.0001f) return Vector3.zero;

            var direction = velocity.normalized;
            var position = transform.position;
            var avoidance = Vector3.zero;

            if (Physics.SphereCast(
                    position,
                    obstacleProbeRadius,
                    direction,
                    out var forwardHit,
                    obstacleLookAhead,
                    obstacleMask,
                    QueryTriggerInteraction.Ignore)) {
                var awayFromHit = Vector3.Reflect(direction, forwardHit.normal).normalized;
                avoidance += awayFromHit;
            }

            if (Physics.Raycast(
                    position,
                    Vector3.down,
                    out var floorHit,
                    floorClearance,
                    obstacleMask,
                    QueryTriggerInteraction.Ignore)) {
                var floorStrength = Mathf.InverseLerp(floorClearance, 0f, floorHit.distance);
                avoidance += Vector3.up * floorStrength;
            }

            return avoidance.normalized;
        }
        #endregion
    }
}
