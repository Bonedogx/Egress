using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// A path (open) or filled polygon (closed) built from world-space points.
    /// Open: the emitter follows the path. Closed: the emitter follows the target while it is inside
    /// the polygon (judged on the XZ plane) at the polygon's average height, and the boundary otherwise.
    /// </summary>
    public sealed class ShapeZoneArea : ISidedZoneArea {
        #region Private Fields
        private Vector3[] points = Array.Empty<Vector3>();
        private bool closed;
        private float planeY;
        #endregion

        #region Properties
        public int PointCount => points.Length;
        public bool IsClosedPolygon => closed && points.Length >= 3;
        #endregion

        #region Public API
        public void SetPoints(IReadOnlyList<Vector3> worldPoints, bool closedShape) {
            if (points.Length != worldPoints.Count) points = new Vector3[worldPoints.Count];

            float sumY = 0f;
            for (int i = 0; i < points.Length; i++) {
                points[i] = worldPoints[i];
                sumY += points[i].y;
            }

            planeY = points.Length > 0 ? sumY / points.Length : 0f;
            closed = closedShape;
        }

        public bool TryGetClosest(Vector3 target, float searchLimit, out Vector3 point, out float signedDistance) {
            point = default;
            signedDistance = float.PositiveInfinity;
            if (points.Length == 0) return false;

            if (IsClosedPolygon && ContainsXZ(target)) {
                point = new Vector3(target.x, planeY, target.z);
                ClosestOnBoundary(point, out _, out float depth);
                signedDistance = -depth;
                return true; // inside is always within any non-negative limit
            }

            ClosestOnBoundary(target, out point, out float distance);
            signedDistance = distance;
            return distance <= searchLimit;
        }
        /// <summary>
        /// Closest point on one side of the target. Inside a closed polygon both sides return the same
        /// point as <see cref="TryGetClosest"/>, so Dual Audio collapses to one position there.
        /// </summary>
        public bool TryGetClosestOnSide(Vector3 target, float searchLimit, Vector3 sideAxis, int side,
            out Vector3 point, out float signedDistance) {
            point = default;
            signedDistance = float.PositiveInfinity;
            if (points.Length == 0) return false;

            if (IsClosedPolygon && ContainsXZ(target)) return TryGetClosest(target, searchLimit, out point, out signedDistance);

            float bestSqr = float.PositiveInfinity;
            if (points.Length == 1) {
                if (side * Vector3.Dot(points[0] - target, sideAxis) >= 0f) {
                    point = points[0];
                    bestSqr = (target - point).sqrMagnitude;
                }
            } else {
                int segments = IsClosedPolygon ? points.Length : points.Length - 1;
                for (int i = 0; i < segments; i++) {
                    if (!ZoneGeometry.ClipSegmentToHalfSpace(points[i], points[(i + 1) % points.Length], target, sideAxis, side,
                            out Vector3 a, out Vector3 b)) continue;

                    Vector3 candidate = ZoneGeometry.ClosestPointOnSegment(target, a, b);
                    float sqr = (target - candidate).sqrMagnitude;
                    if (sqr >= bestSqr) continue;

                    bestSqr = sqr;
                    point = candidate;
                }
            }

            if (float.IsInfinity(bestSqr)) return false;

            signedDistance = Mathf.Sqrt(bestSqr);
            return signedDistance <= searchLimit;
        }
        #endregion

        #region Private API
        private void ClosestOnBoundary(Vector3 p, out Vector3 best, out float distance) {
            best = points[0];
            float bestSqr = (p - best).sqrMagnitude;
            int segments = IsClosedPolygon ? points.Length : points.Length - 1;

            for (int i = 0; i < segments; i++) {
                Vector3 candidate = ZoneGeometry.ClosestPointOnSegment(p, points[i], points[(i + 1) % points.Length]);
                float sqr = (p - candidate).sqrMagnitude;
                if (sqr >= bestSqr) continue;

                bestSqr = sqr;
                best = candidate;
            }

            distance = Mathf.Sqrt(bestSqr);
        }

        // Even-odd rule on the XZ plane.
        private bool ContainsXZ(Vector3 p) {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++) {
                Vector3 a = points[i], b = points[j];
                if ((a.z > p.z) != (b.z > p.z) && p.x < (b.x - a.x) * (p.z - a.z) / (b.z - a.z) + a.x) {
                    inside = !inside;
                }
            }

            return inside;
        }
        #endregion
    }
}