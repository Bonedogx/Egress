using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>Small closest-point helpers shared by the zone areas.</summary>
    public static class ZoneGeometry {
        public static Vector3 ClosestPointOnSegment(Vector3 p, Vector3 a, Vector3 b) {
            Vector3 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            if (lengthSqr < 1e-12f) return a;

            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lengthSqr);
            return a + ab * t;
        }

        /// <summary>Closest point on triangle abc to p (Ericson, Real-Time Collision Detection).</summary>
        public static Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;

            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));

            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return b + (c - b) * w;
            }

            float denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }

        /// <summary>
        /// Clips segment ab to the half-space where <c>side * dot(p - planePoint, axis) &gt;= 0</c>.
        /// Returns false when the segment lies entirely outside it.
        /// </summary>
        public static bool ClipSegmentToHalfSpace(Vector3 a, Vector3 b, Vector3 planePoint, Vector3 axis, int side,
            out Vector3 clippedA, out Vector3 clippedB) {
            float da = side * Vector3.Dot(a - planePoint, axis);
            float db = side * Vector3.Dot(b - planePoint, axis);
            clippedA = a;
            clippedB = b;

            if (da >= 0f && db >= 0f) return true;
            if (da < 0f && db < 0f) return false;

            Vector3 crossing = a + (b - a) * (da / (da - db));
            if (da >= 0f) clippedB = crossing;
            else clippedA = crossing;
            return true;
        }

        /// <summary>
        /// Clips triangle abc to the half-space where <c>side * dot(p - planePoint, axis) &gt;= 0</c>
        /// (Sutherland-Hodgman). Writes a convex polygon of 0, 3 or 4 vertices into
        /// <paramref name="output"/> (length 4 or more) and returns the vertex count.
        /// </summary>
        public static int ClipTriangleToHalfSpace(Vector3 a, Vector3 b, Vector3 c, Vector3 planePoint, Vector3 axis,
            int side, Vector3[] output) {
            float d0 = side * Vector3.Dot(a - planePoint, axis);
            float d1 = side * Vector3.Dot(b - planePoint, axis);
            float d2 = side * Vector3.Dot(c - planePoint, axis);

            int count = 0;
            AddEdge(a, d0, b, d1, output, ref count);
            AddEdge(b, d1, c, d2, output, ref count);
            AddEdge(c, d2, a, d0, output, ref count);
            return count;
        }

        private static void AddEdge(Vector3 from, float dFrom, Vector3 to, float dTo, Vector3[] output, ref int count) {
            if (dFrom >= 0f) output[count++] = from;
            if ((dFrom >= 0f) != (dTo >= 0f)) output[count++] = from + (to - from) * (dFrom / (dFrom - dTo));
        }
    }
}