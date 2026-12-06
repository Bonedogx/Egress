using System;
using UnityEngine;

namespace Blackbox.Pathfinding.Graphs {
    /// <summary>How many neighbours each node can connect to.</summary>
    public enum GridConnectivity {
        /// <summary>Up, down, left, right.</summary>
        FourWay,
        /// <summary>The four orthogonal neighbours plus the four diagonals.</summary>
        EightWay
    }

    /// <summary>
    /// Immutable, validated description of a grid's shape and placement.
    /// </summary>
    /// <remarks>
    /// Grid frame: the grid's local X and Z axes span the grid plane and local Y is height.
    /// <see cref="Origin"/> is the world position of the outer corner of cell (0, 0), i.e. the
    /// minimum-X, minimum-Z corner. <see cref="Rotation"/> rotates the whole local frame
    /// about <see cref="Origin"/>.
    /// </remarks>
    public readonly struct GridSettings {
        #region Properties
        public int Width { get; }
        public int Depth { get; }
        public float NodeSize { get; }
        public Vector3 Origin { get; }
        public Quaternion Rotation { get; }
        public GridConnectivity Connectivity { get; }
        public bool AllowCornerCutting { get; }

        /// <summary>
        /// Largest height difference (grid-local Y) between two nodes for them to be connected.
        /// <c>float.PositiveInfinity</c> (default) disables the limit.
        /// </summary>
        public float MaxStepHeight { get; }

        public int NodeCount => Width * Depth;
        #endregion

        #region Constructor
        /// <exception cref="ArgumentOutOfRangeException">Width/depth &lt; 1, node count overflows an int, node size is not a positive finite number, or max step height is negative/NaN.</exception>
        /// <exception cref="ArgumentException">Origin is not finite, or rotation is not a usable quaternion.</exception>
        public GridSettings(int width, int depth, float nodeSize, Vector3 origin = default,
            Quaternion? rotation = null, GridConnectivity connectivity = GridConnectivity.EightWay,
            bool allowCornerCutting = false, float maxStepHeight = float.PositiveInfinity) {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be at least 1.");
            if (depth < 1) throw new ArgumentOutOfRangeException(nameof(depth), depth, "Depth must be at least 1.");
            if ((long)width * depth > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(width), "Width * depth exceeds the maximum node count.");
            if (!(nodeSize > 0f) || float.IsInfinity(nodeSize))
                throw new ArgumentOutOfRangeException(nameof(nodeSize), nodeSize, "Node size must be a positive, finite number.");
            if (!(maxStepHeight >= 0f))
                throw new ArgumentOutOfRangeException(nameof(maxStepHeight), maxStepHeight, "Max step height must be >= 0 (or infinity for no limit).");
            if (!IsFinite(origin)) throw new ArgumentException("Origin must be finite.", nameof(origin));

            Quaternion q = rotation ?? Quaternion.identity;
            float magnitude = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (!float.IsFinite(magnitude) || magnitude < 1e-6f)
                throw new ArgumentException("Rotation must be a finite, non-zero quaternion.", nameof(rotation));

            Width = width;
            Depth = depth;
            NodeSize = nodeSize;
            Origin = origin;
            Rotation = new Quaternion(q.x / magnitude, q.y / magnitude, q.z / magnitude, q.w / magnitude);
            Connectivity = connectivity;
            AllowCornerCutting = allowCornerCutting;
            MaxStepHeight = maxStepHeight;
        }
        #endregion

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}