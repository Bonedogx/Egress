using System;
using UnityEngine;

namespace Blackbox.Pathfinding.Integration {
    /// <summary>Physics parameters used by <see cref="GridScanner"/> to decide which cells are walkable.</summary>
    public sealed class GridScanSettings {
        /// <summary>
        /// When true, a ray is cast down from above each cell to find the ground (its height is stored
        /// on the node). When false, every cell is treated as flat ground at the grid plane.
        /// </summary>
        public bool UseGroundRaycast = true;

        /// <summary>Layers the ground ray can hit.</summary>
        public LayerMask GroundMask = ~0;

        /// <summary>Layers that block movement. Keep these separate from the ground layers.</summary>
        public LayerMask ObstacleMask;

        /// <summary>How far above the grid plane the ground ray starts (along the grid's up axis).</summary>
        public float RayStartHeight = 20f;

        /// <summary>Ground ray length. Must reach below the lowest ground you expect.</summary>
        public float RayLength = 40f;

        /// <summary>Ground steeper than this (degrees from the grid's up axis) is unwalkable.</summary>
        public float MaxSlopeDegrees = 45f;

        /// <summary>Radius of the agent capsule used for the obstacle check.</summary>
        public float AgentRadius = 0.4f;

        /// <summary>Height of the agent capsule.</summary>
        public float AgentHeight = 1.8f;

        /// <summary>Clearance above the ground the capsule starts at, so small bumps are ignored.</summary>
        public float StepHeight = 0.3f;

        /// <exception cref="ArgumentOutOfRangeException">A value is outside its valid range.</exception>
        public void Validate() {
            if (!(RayStartHeight > 0f)) throw new ArgumentOutOfRangeException(nameof(RayStartHeight), RayStartHeight, "Must be > 0.");
            if (!(RayLength > 0f)) throw new ArgumentOutOfRangeException(nameof(RayLength), RayLength, "Must be > 0.");
            if (!(MaxSlopeDegrees > 0f && MaxSlopeDegrees <= 90f)) throw new ArgumentOutOfRangeException(nameof(MaxSlopeDegrees), MaxSlopeDegrees, "Must be in (0, 90].");
            if (!(AgentRadius > 0f)) throw new ArgumentOutOfRangeException(nameof(AgentRadius), AgentRadius, "Must be > 0.");
            if (!(AgentHeight > 0f)) throw new ArgumentOutOfRangeException(nameof(AgentHeight), AgentHeight, "Must be > 0.");
            if (!(StepHeight >= 0f)) throw new ArgumentOutOfRangeException(nameof(StepHeight), StepHeight, "Must be >= 0.");
        }
    }

    /// <summary>Counts from a scan: how many cells ended up walkable and why the rest did not.</summary>
    public struct GridScanReport {
        public int Total;
        public int Walkable;
        public int NoGround;
        public int TooSteep;
        public int Obstructed;

        public override string ToString() =>
            $"{Walkable}/{Total} walkable (no ground: {NoGround}, too steep: {TooSteep}, obstructed: {Obstructed})";
    }
}