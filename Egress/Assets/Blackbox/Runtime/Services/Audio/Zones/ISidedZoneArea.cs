using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// An area that can answer "what is the closest point on this side of the target?". Needed for Dual
    /// Audio, which places one emitter on each side of the listener.
    /// </summary>
    public interface ISidedZoneArea : IZoneArea {
        /// <param name="sideAxis">Normalized axis that defines the sides (the listener's right vector).</param>
        /// <param name="side">-1 for the negative side (left), +1 for the positive side (right).</param>
        /// <returns>False when the area has nothing on that side within <paramref name="searchLimit"/>.</returns>
        bool TryGetClosestOnSide(Vector3 target, float searchLimit, Vector3 sideAxis, int side,
            out Vector3 point, out float signedDistance);
    }
}