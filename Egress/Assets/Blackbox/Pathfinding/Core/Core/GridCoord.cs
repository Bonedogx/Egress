using System;

namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>
    /// Integer cell coordinate on a grid. X runes along grid's local X Axis and Z along the local Z.
    /// Cell (0, 0) is the cell at the grid origin corner.
    /// </summary>
    public readonly struct GridCoord : IEquatable<GridCoord> {
        #region Fields

        public readonly int X;
        public readonly int Z;

        #endregion
    
        #region Constructor

        public GridCoord(int x, int z) {
            X = x;
            Z = z;
        }
    
        #endregion
    
        #region Equality 
        public bool Equals(GridCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z);
    
        public static bool operator == (GridCoord left, GridCoord right) => left.Equals(right);
        public static bool operator != (GridCoord left, GridCoord right) => !left.Equals(right);
        #endregion
    
        public override string ToString() => $"({X}, {Z})";
    }
}