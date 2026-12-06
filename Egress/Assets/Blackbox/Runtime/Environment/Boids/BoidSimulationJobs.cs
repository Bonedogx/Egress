using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Blackbox.Runtime.Environment.Boids {
    /// <summary>
    /// Unmanaged snapshot of a boid. It contains no GameObject, Transform,
    /// Rigidbody, Collider, or other managed Unity object references.
    /// </summary>
    public struct BoidSimulationInput {
        public float3 Position;
        public float3 Velocity;
        public float3 Forward;
        public float3 ObstacleAvoidance;
        public float3 BoundsCenter;

        public float MaxSpeed;
        public float AccelerationForce;
        public float SeparationDistanceSqr;
        public float AlignmentDistanceSqr;
        public float CohesionDistanceSqr;
        public float NeighborScanRadius;
        public float SeparationWeight;
        public float AlignmentWeight;
        public float CohesionWeight;
        public float BoundsWeight;
        public float ObstacleWeight;
        public float BoundsRadius;

        public int NeighborMask;
        public int Layer;
        public bool UseBounds;
        public bool ConstrainY;
    }

    /// <summary>Builds a spatial hash grid in parallel, with one entry per boid.</summary>
    [BurstCompile]
    public struct BuildBoidSpatialGridJob : IJobParallelFor {
        [ReadOnly] public NativeArray<BoidSimulationInput> Inputs;
        public NativeParallelMultiHashMap<int3, int>.ParallelWriter Grid;
        public float CellSize;

        public void Execute(int index) {
            var position = Inputs[index].Position;
            var cell = (int3)math.floor(position / CellSize);
            Grid.Add(cell, index);
        }
    }

    /// <summary>Calculates one boid's next velocity independently of every other iteration.</summary>
    [BurstCompile]
    public struct CalculateBoidVelocitiesJob : IJobParallelFor {
        [ReadOnly] public NativeArray<BoidSimulationInput> Inputs;
        [ReadOnly] public NativeParallelMultiHashMap<int3, int>.ReadOnly Grid;
        [WriteOnly] public NativeArray<float3> OutputVelocities;
        public float CellSize;
        public float DeltaTime;

        public void Execute(int index) {
            OutputVelocities[index] = BoidSimulationMath.CalculateVelocity(
                Inputs,
                Grid,
                index,
                CellSize,
                DeltaTime
            );
        }
    }

    /// <summary>
    /// Shared steering math used by both the standard main-thread path and
    /// the Burst job path. Keeping one implementation prevents behavior drift.
    /// </summary>
    public static class BoidSimulationMath {
        public static float3 CalculateVelocity(
            NativeArray<BoidSimulationInput> inputs,
            NativeParallelMultiHashMap<int3, int>.ReadOnly grid,
            int index,
            float cellSize,
            float deltaTime) {

            var data = inputs[index];
            var separation = float3.zero;
            var alignmentVelocity = float3.zero;
            var cohesionCenter = float3.zero;
            var separationCount = 0;
            var alignmentCount = 0;
            var cohesionCount = 0;

            var centerCell = (int3)math.floor(data.Position / cellSize);
            var cellRange = math.max(1, (int)math.ceil(data.NeighborScanRadius / cellSize));

            // The cell size is the largest neighbor scan radius in this flock,
            // so this will normally inspect the current cell and its 26 neighbors.
            for (var x = -cellRange; x <= cellRange; x++) {
                for (var y = -cellRange; y <= cellRange; y++) {
                    for (var z = -cellRange; z <= cellRange; z++) {
                        var cell = centerCell + new int3(x, y, z);
                        if (!grid.TryGetFirstValue(cell, out var otherIndex, out var iterator))
                            continue;

                        do {
                            if (otherIndex == index)
                                continue;

                            var other = inputs[otherIndex];
                            if ((data.NeighborMask & (1 << other.Layer)) == 0)
                                continue;

                            var offset = other.Position - data.Position;
                            var distanceSqr = math.lengthsq(offset);

                            // Separation: push away from nearby boids.
                            if (distanceSqr <= data.SeparationDistanceSqr && distanceSqr > 0.0001f) {
                                separation -= offset / distanceSqr;
                                separationCount++;
                            }

                            // Alignment: match the average velocity of nearby boids.
                            if (distanceSqr <= data.AlignmentDistanceSqr) {
                                alignmentVelocity += other.Velocity;
                                alignmentCount++;
                            }

                            // Cohesion: steer toward the average position of nearby boids.
                            if (distanceSqr <= data.CohesionDistanceSqr) {
                                cohesionCenter += other.Position;
                                cohesionCount++;
                            }
                        }
                        while (grid.TryGetNextValue(out otherIndex, ref iterator));
                    }
                }
            }

            if (separationCount > 0)
                separation /= separationCount;

            var alignment = alignmentCount > 0
                ? math.normalizesafe(alignmentVelocity / alignmentCount)
                : data.Forward;

            var cohesion = cohesionCount > 0
                ? math.normalizesafe(cohesionCenter / cohesionCount - data.Position)
                : float3.zero;

            var boundsSteer = float3.zero;
            if (data.UseBounds) {
                var offsetFromCenter = data.Position - data.BoundsCenter;
                var distanceFromCenter = math.length(offsetFromCenter);
                var innerRadius = data.BoundsRadius * 0.85f;

                if (distanceFromCenter > innerRadius) {
                    var range = math.max(data.BoundsRadius - innerRadius, 0.0001f);
                    var strength = math.saturate((distanceFromCenter - innerRadius) / range);
                    boundsSteer = math.normalizesafe(-offsetFromCenter) * strength;
                }
            }

            var steering =
                separation * data.SeparationWeight +
                alignment * data.AlignmentWeight +
                cohesion * data.CohesionWeight +
                boundsSteer * data.BoundsWeight +
                data.ObstacleAvoidance * data.ObstacleWeight;

            if (math.lengthsq(steering) < 0.0001f)
                steering = data.Forward;

            var acceleration = math.normalizesafe(steering) * data.AccelerationForce;
            var nextVelocity = data.Velocity + acceleration * deltaTime;

            if (data.ConstrainY)
                nextVelocity.y = 0f;

            var speedSqr = math.lengthsq(nextVelocity);
            var maxSpeedSqr = data.MaxSpeed * data.MaxSpeed;
            if (speedSqr > maxSpeedSqr && speedSqr > 0.0001f)
                nextVelocity *= data.MaxSpeed * math.rsqrt(speedSqr);

            return nextVelocity;
        }
    }
}
