using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// A region an <see cref="AudioZone"/> can track a target against. Implementations are pure
    /// geometry (no scene access during queries), so they can be unit tested without GameObjects.
    /// </summary>
    public interface IZoneArea {
        /// <summary>
        /// Finds the point on the area the emitter should sit at for the given target position.
        /// </summary>
        /// <param name="target">World position of the thing being tracked.</param>
        /// <param name="searchLimit">Areas may return false (and skip work) when nothing is within this distance. Use <c>float.PositiveInfinity</c> for no limit.</param>
        /// <param name="point">World position for the emitter.</param>
        /// <param name="signedDistance">Distance from the target to the area. Positive outside, negative inside a closed shape, never negative for paths or meshes.</param>
        /// <returns>False when the area is empty or the closest point is beyond <paramref name="searchLimit"/>.</returns>
        bool TryGetClosest(Vector3 target, float searchLimit, out Vector3 point, out float signedDistance);
    }
}