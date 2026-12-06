using System;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;

namespace Blackbox.Pathfinding.Graphs {
    /// <summary>
    /// The eight neighbor directions of a grid cell and their lookup tables.
    /// </summary>
    /// <remarks>
    /// Directions 0-3 are orthogonal and 4-7 are diagonal, so a four-way grid only ever uses
    /// bits 0-3 of a node's connection mask:
    /// <code>
    /// 0 = +Z   1 = +X   2 = -Z   3 = -X
    /// 4 = +X+Z 5 = +X-Z 6 = -X-Z 7 = -X+Z
    /// </code>
    /// Offsets are in grid-local cell space and are not affected by grid rotation.
    /// </remarks>
    public static class GridDirections {
        public const int Count = 8;
        public const int OrthogonalCount = 4;

        private static readonly int[] OffsetX = { 0, 1, 0, -1, 1, 1, -1, -1 };
        private static readonly int[] OffsetZ = { 1, 0, -1, 0, 1, -1, -1, 1 };

        // For each diagonal, the two orthogonal directions it is composed of.
        private static readonly int[] ComponentA = { -1, -1, -1, -1, 1, 1, 3, 3 };
        private static readonly int[] ComponentB = { -1, -1, -1, -1, 0, 2, 2, 0 };

        /// <summary>True for directions 4-7.</summary>
        public static bool IsDiagonal(int direction) {
            Validate(direction);
            return direction >= OrthogonalCount;
        }

        /// <summary>Cell offset of a direction.</summary>
        public static GridCoord GetOffset(int direction) {
            Validate(direction);
            return new GridCoord(OffsetX[direction], OffsetZ[direction]);
        }

        /// <summary>The direction pointing the other way (0&lt;-&gt;2, 1&lt;-&gt;3, 4&lt;-&gt;6, 5&lt;-&gt;7).</summary>
        public static int Opposite(int direction) {
            Validate(direction);
            return direction < OrthogonalCount ? (direction + 2) % 4 : (direction - 4 + 2) % 4 + 4;
        }

        /// <summary>The two orthogonal directions that make up a diagonal.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Direction is not a diagonal (4-7).</exception>
        public static void GetDiagonalComponents(int direction, out int first, out int second) {
            if (direction < OrthogonalCount || direction >= Count)
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "Direction must be a diagonal (4-7).");
            first = ComponentA[direction];
            second = ComponentB[direction];
        }

        internal static int X(int direction) => OffsetX[direction];
        internal static int Z(int direction) => OffsetZ[direction];

        private static void Validate(int direction) {
            if ((uint)direction >= Count)
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "Direction must be in [0, 8).");
        }
    }
}