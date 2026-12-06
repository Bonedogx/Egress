using System;

namespace Blackbox.Pathfinding.Core.Core {
    /// <summary>Identifies a runtime blocker added to a graph, so it can be removed again later.</summary>
    public readonly struct BlockerHandle : IEquatable<BlockerHandle> {
        public readonly int Id;

        public BlockerHandle(int id) => Id = id;

        /// <summary>True for handles returned by a graph. <c>default</c> is not valid.</summary>
        public bool IsValid => Id > 0;

        public bool Equals(BlockerHandle other) => Id == other.Id;
        public override bool Equals(object obj) => obj is BlockerHandle other && Equals(other);
        public override int GetHashCode() => Id;
        public static bool operator ==(BlockerHandle a, BlockerHandle b) => a.Id == b.Id;
        public static bool operator !=(BlockerHandle a, BlockerHandle b) => a.Id != b.Id;
        public override string ToString() => IsValid ? $"Blocker#{Id}" : "Blocker#none";
    }
}