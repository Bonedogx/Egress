using System;

namespace Blackbox.Pathfinding.Requests {
    /// <summary>Identifies a submitted path request, for cancelling it or matching its result.</summary>
    public readonly struct RequestHandle : IEquatable<RequestHandle> {
        public readonly int Id;

        public RequestHandle(int id) => Id = id;

        /// <summary>True for handles returned by a manager. <c>default</c> is not valid.</summary>
        public bool IsValid => Id > 0;

        public bool Equals(RequestHandle other) => Id == other.Id;
        public override bool Equals(object obj) => obj is RequestHandle other && Equals(other);
        public override int GetHashCode() => Id;
        public static bool operator ==(RequestHandle a, RequestHandle b) => a.Id == b.Id;
        public static bool operator !=(RequestHandle a, RequestHandle b) => a.Id != b.Id;
        public override string ToString() => IsValid ? $"Request#{Id}" : "Request#none";
    }
}