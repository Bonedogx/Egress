using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Core.Extensions;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

namespace Blackbox.Runtime.Environment.Boids {
    [AddComponentMenu("Blackbox/Environment/BoidSpawner")]
    public class BoidSpawner : MonoBehaviour {
        #region Inspector Fields
        [Title("Settings")]

        [Header("Prefab")]
        [SerializeField] private GameObject boidPrefab;

        [Header("Spawn")]
        [SerializeField, Min(1)] private int boidCount = 60;
        [SerializeField] private Vector3 spawnExtents = new(14f, 6f, 14f);
        [SerializeField, Min(0.1f)] private float boidScale = 0.5f;

        [Header("Pooling")]
        [SerializeField, Min(0)] private int prewarmCount = 60;
        [SerializeField, Min(1)] private int maxRetainedPoolSize = 500;

        [Header("Simulation Optimization")]
        [SerializeField] private bool useBurstJobs;
        [SerializeField, Min(1)] private int jobBatchSize = 32;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float baseSpeed = 7f;
        [SerializeField, Min(0f)] private float speedVariance = 1.5f;
        [SerializeField, Min(0.5f)] private float flockBoundsRadius = 30f;

        [Header("Vertical Constraint")]
        [SerializeField] private bool constrainY;
        [SerializeField, ShowIf(nameof(constrainY))] private float constrainedY = 4f;
        #endregion

        #region Private Fields
        private readonly List<BoidAgent> spawnedBoids = new();
        private Transform runtimeRoot;
        private ObjectPool<BoidAgent> boidPool;

        // Persistent native containers avoid allocating job memory every FixedUpdate.
        private NativeArray<BoidSimulationInput> simulationInputs;
        private NativeArray<float3> simulationOutputs;
        private NativeParallelMultiHashMap<int3, int> spatialGrid;
        #endregion

        #region Unity Lifecycles
        private void OnEnable() {
            for (var i = 0; i < spawnedBoids.Count; i++) {
                if (spawnedBoids[i])
                    spawnedBoids[i].SetManagedBySpawner(true);
            }
        }

        private void OnDisable() {
            // If the coordinator is disabled, let active agents fall back to
            // their standalone FixedUpdate simulation rather than freezing.
            for (var i = 0; i < spawnedBoids.Count; i++) {
                if (spawnedBoids[i])
                    spawnedBoids[i].SetManagedBySpawner(false);
            }
        }

        private void FixedUpdate() {
            SimulateFlock();
        }

        private void OnDestroy() {
            ClearPool();
        }
        #endregion

        #region Public API
        [ContextMenu("Spawn Flock")]
        [Button("Spawn Flock")]
        public void SpawnFlock() {
            if (!boidPrefab) {
                Debug.LogWarning("BoidSpawner requires a boid prefab.", this);
                return;
            }

            ClearFlock();
            EnsureRuntimeRoot();
            EnsurePool();

            for (var i = 0; i < boidCount; i++) {
                var boid = GetBoid(i);
                if (boid)
                    spawnedBoids.Add(boid);
            }
        }

        [ContextMenu("Clear Flock")]
        [Button("Clear Flock")]
        public void ClearFlock() {
            for (var i = spawnedBoids.Count - 1; i >= 0; i--) {
                var boid = spawnedBoids[i];
                if (!boid) continue;

                if (boidPool != null)
                    boidPool.Release(boid);
                else
                    DestroyOwnedGameObject(boid.gameObject);
            }

            spawnedBoids.Clear();
        }

        [ContextMenu("Clear Pool")]
        [Button("Clear Pool")]
        public void ClearPool() {
            ClearFlock();

            if (boidPool != null) {
                boidPool.Clear();
                boidPool = null;
            }

            DisposeSimulationStorage();

            if (runtimeRoot) {
                DestroyOwnedGameObject(runtimeRoot.gameObject);
                runtimeRoot = null;
            }
        }
        #endregion

        #region Simulation
        private void SimulateFlock() {
            RemoveDestroyedBoids();

            var count = spawnedBoids.Count;
            if (count == 0)
                return;

            EnsureSimulationStorage(count);

            // Snapshot Unity object state before entering jobs. Physics queries and
            // Rigidbody/Transform access remain on the main thread.
            var cellSize = 0.1f;
            for (var i = 0; i < count; i++) {
                var boid = spawnedBoids[i];
                simulationInputs[i] = boid.CaptureSimulationInput();
                cellSize = Mathf.Max(cellSize, boid.NeighborScanRadius);
            }

            var deltaTime = Time.fixedDeltaTime;
            if (useBurstJobs)
                SimulateWithBurst(count, cellSize, deltaTime);
            else
                SimulateOnMainThread(count, cellSize, deltaTime);

            // Unity objects are only touched after all native job work has completed.
            for (var i = 0; i < count; i++)
                spawnedBoids[i].ApplySimulationVelocity(simulationOutputs[i], deltaTime);
        }

        private void SimulateOnMainThread(int count, float cellSize, float deltaTime) {
            spatialGrid.Clear();

            for (var i = 0; i < count; i++) {
                var position = simulationInputs[i].Position;
                var cell = (int3)math.floor(position / cellSize);
                spatialGrid.Add(cell, i);
            }

            var readOnlyGrid = spatialGrid.AsReadOnly();
            for (var i = 0; i < count; i++) {
                simulationOutputs[i] = BoidSimulationMath.CalculateVelocity(
                    simulationInputs,
                    readOnlyGrid,
                    i,
                    cellSize,
                    deltaTime
                );
            }
        }

        private void SimulateWithBurst(int count, float cellSize, float deltaTime) {
            spatialGrid.Clear();

            var buildGridJob = new BuildBoidSpatialGridJob {
                Inputs = simulationInputs,
                Grid = spatialGrid.AsParallelWriter(),
                CellSize = cellSize
            };

            var buildHandle = buildGridJob.Schedule(
                count,
                Mathf.Max(1, jobBatchSize)
            );

            var calculateJob = new CalculateBoidVelocitiesJob {
                Inputs = simulationInputs,
                Grid = spatialGrid.AsReadOnly(),
                OutputVelocities = simulationOutputs,
                CellSize = cellSize,
                DeltaTime = deltaTime
            };

            var calculateHandle = calculateJob.Schedule(
                count,
                Mathf.Max(1, jobBatchSize),
                buildHandle
            );

            // We need the results for this physics tick before applying Rigidbody velocities.
            calculateHandle.Complete();
        }
        #endregion

        #region Pool Management
        private void EnsurePool() {
            if (boidPool != null) return;

            var maxSize = Mathf.Max(1, maxRetainedPoolSize);
            var defaultCapacity = Mathf.Clamp(prewarmCount, 0, maxSize);

            boidPool = new ObjectPool<BoidAgent>(
                CreatePooledBoid,
                OnTakeFromPool,
                OnReturnToPool,
                OnDestroyPooledBoid,
                true,
                defaultCapacity,
                maxSize
            );

            PrewarmPool();
        }

        private void PrewarmPool() {
            var targetCount = Mathf.Clamp(prewarmCount, 0, maxRetainedPoolSize);
            if (targetCount == 0) return;

            var prewarmedBoids = new List<BoidAgent>(targetCount);
            for (var i = 0; i < targetCount; i++)
                prewarmedBoids.Add(boidPool.Get());

            for (var i = 0; i < prewarmedBoids.Count; i++)
                boidPool.Release(prewarmedBoids[i]);
        }

        private BoidAgent CreatePooledBoid() {
            var instance = Instantiate(
                boidPrefab,
                transform.position,
                Quaternion.identity,
                runtimeRoot
            );

            instance.name = "Boid_Pooled";
            instance.transform.localScale = Vector3.one * boidScale;
            instance.GetOrAdd<CapsuleCollider>().isTrigger = false;
            instance.GetOrAdd<Rigidbody>();

            var boid = instance.GetOrAdd<BoidAgent>();
            instance.SetActive(false);
            return boid;
        }

        private void OnTakeFromPool(BoidAgent boid) {
            if (!boid) return;

            boid.gameObject.SetActive(true);
            boid.SetManagedBySpawner(true);
        }

        private void OnReturnToPool(BoidAgent boid) {
            if (!boid) return;

            boid.SetManagedBySpawner(false);
            boid.PrepareForPool();
            boid.gameObject.SetActive(false);
        }

        private void OnDestroyPooledBoid(BoidAgent boid) {
            if (boid)
                DestroyOwnedGameObject(boid.gameObject);
        }

        private BoidAgent GetBoid(int index) {
            var boid = boidPool.Get();
            if (!boid) return null;

            var spawnPosition = transform.position + GetRandomSpawnOffset();
            boid.gameObject.name = $"Boid{index:000}";
            boid.transform.localScale = Vector3.one * boidScale;
            boid.ConfigureBounds(transform.position, flockBoundsRadius, true);
            boid.ConfigureSpeed(baseSpeed + Random.Range(-speedVariance, speedVariance));
            boid.ConfigureVerticalConstraint(constrainY, constrainedY);
            boid.PrepareForSpawn(spawnPosition);

            return boid;
        }
        #endregion

        #region Native Memory Management
        private void EnsureSimulationStorage(int count) {
            if (simulationInputs.IsCreated &&
                simulationOutputs.IsCreated &&
                spatialGrid.IsCreated &&
                simulationInputs.Length == count)
                return;

            DisposeSimulationStorage();

            simulationInputs = new NativeArray<BoidSimulationInput>(count, Allocator.Persistent);
            simulationOutputs = new NativeArray<float3>(count, Allocator.Persistent);
            spatialGrid = new NativeParallelMultiHashMap<int3, int>(count, Allocator.Persistent);
        }

        private void DisposeSimulationStorage() {
            // All jobs are completed synchronously before this method can be reached.
            if (simulationInputs.IsCreated) simulationInputs.Dispose();
            if (simulationOutputs.IsCreated) simulationOutputs.Dispose();
            if (spatialGrid.IsCreated) spatialGrid.Dispose();
        }
        #endregion

        #region Utility
        private void RemoveDestroyedBoids() {
            for (var i = spawnedBoids.Count - 1; i >= 0; i--) {
                if (!spawnedBoids[i])
                    spawnedBoids.RemoveAt(i);
            }
        }

        private void EnsureRuntimeRoot() {
            if (runtimeRoot) return;

            var root = new GameObject("BoidsRuntime");
            root.transform.SetParent(transform, false);
            runtimeRoot = root.transform;
        }

        private Vector3 GetRandomSpawnOffset() {
            return new Vector3(
                Random.Range(-spawnExtents.x, spawnExtents.x),
                constrainY ? 0f : Random.Range(-spawnExtents.y, spawnExtents.y),
                Random.Range(-spawnExtents.z, spawnExtents.z)
            );
        }

        private void DestroyOwnedGameObject(GameObject target) {
            if (!target) return;

            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
        #endregion
    }
}
