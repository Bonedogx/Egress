using System.Collections.Generic;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// The surface of one or more meshes. Vertices are baked to world space in <see cref="Rebuild"/>,
    /// so the meshes are treated as static: call Rebuild again if they move. Meshes need Read/Write
    /// enabled. Cost is O(triangles) for every mesh whose bounds are within the search limit, so prefer
    /// a low-poly proxy mesh over the visual one.
    /// </summary>
    public sealed class MeshZoneArea : ISidedZoneArea {
        #region Entry
        private sealed class Entry {
            public Bounds Bounds;
            public Vector3[] Vertices;
            public int[] Triangles;
        }
        #endregion

        #region Private Fields
        private readonly List<Entry> entries = new();
        private readonly Vector3[] clipBuffer = new Vector3[4];
        #endregion

        #region Properties
        public int TriangleCount { get; private set; }
        #endregion

        #region Public API
        public void Rebuild(IReadOnlyList<MeshFilter> filters) {
            entries.Clear();
            TriangleCount = 0;
            if (filters == null) return;

            foreach (MeshFilter filter in filters) {
                if (filter == null || filter.sharedMesh == null) continue;

                Mesh mesh = filter.sharedMesh;
                if (!mesh.isReadable) {
                    CustomLogger.LogWarning(true, $"MeshZoneArea: '{mesh.name}' is not Read/Write enabled and was skipped.");
                    continue;
                }

                Vector3[] local = mesh.vertices;
                if (local.Length == 0) continue;

                Matrix4x4 localToWorld = filter.transform.localToWorldMatrix;
                var world = new Vector3[local.Length];
                var bounds = new Bounds(localToWorld.MultiplyPoint3x4(local[0]), Vector3.zero);
                for (int i = 0; i < local.Length; i++) {
                    world[i] = localToWorld.MultiplyPoint3x4(local[i]);
                    bounds.Encapsulate(world[i]);
                }

                int[] triangles = mesh.triangles;
                entries.Add(new Entry { Bounds = bounds, Vertices = world, Triangles = triangles });
                TriangleCount += triangles.Length / 3;
            }
        }

        public bool TryGetClosest(Vector3 target, float searchLimit, out Vector3 point, out float signedDistance) {
            point = default;
            signedDistance = float.PositiveInfinity;

            float limit = Mathf.Max(0f, searchLimit);
            float limitSqr = float.IsInfinity(limit) ? float.PositiveInfinity : limit * limit;
            float bestSqr = float.PositiveInfinity;

            foreach (Entry entry in entries) {
                float boundsSqr = entry.Bounds.SqrDistance(target);
                if (boundsSqr > limitSqr || boundsSqr >= bestSqr) continue;

                Vector3[] v = entry.Vertices;
                int[] t = entry.Triangles;
                for (int i = 0; i < t.Length; i += 3) {
                    Vector3 candidate = ZoneGeometry.ClosestPointOnTriangle(target, v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                    float sqr = (target - candidate).sqrMagnitude;
                    if (sqr >= bestSqr) continue;

                    bestSqr = sqr;
                    point = candidate;
                }
            }

            if (float.IsInfinity(bestSqr) || bestSqr > limitSqr) return false;

            signedDistance = Mathf.Sqrt(bestSqr);
            return true;
        }

        public bool TryGetClosestOnSide(Vector3 target, float searchLimit, Vector3 sideAxis, int side,
            out Vector3 point, out float signedDistance) {
            point = default;
            signedDistance = float.PositiveInfinity;

            float limit = Mathf.Max(0f, searchLimit);
            float limitSqr = float.IsInfinity(limit) ? float.PositiveInfinity : limit * limit;
            float bestSqr = float.PositiveInfinity;

            foreach (Entry entry in entries) {
                Bounds bounds = entry.Bounds;
                float boundsSqr = bounds.SqrDistance(target);
                if (boundsSqr > limitSqr || boundsSqr >= bestSqr) continue;

                // Skip meshes whose bounds lie wholly on the other side of the target.
                float centerSide = side * Vector3.Dot(bounds.center - target, sideAxis);
                Vector3 e = bounds.extents;
                float reach = e.x * Mathf.Abs(sideAxis.x) + e.y * Mathf.Abs(sideAxis.y) + e.z * Mathf.Abs(sideAxis.z);
                if (centerSide + reach < 0f) continue;

                Vector3[] v = entry.Vertices;
                int[] t = entry.Triangles;
                for (int i = 0; i < t.Length; i += 3) {
                    int count = ZoneGeometry.ClipTriangleToHalfSpace(v[t[i]], v[t[i + 1]], v[t[i + 2]], target, sideAxis, side, clipBuffer);
                    for (int k = 1; k < count - 1; k++) {
                        Vector3 candidate = ZoneGeometry.ClosestPointOnTriangle(target, clipBuffer[0], clipBuffer[k], clipBuffer[k + 1]);
                        float sqr = (target - candidate).sqrMagnitude;
                        if (sqr >= bestSqr) continue;

                        bestSqr = sqr;
                        point = candidate;
                    }
                }
            }

            if (float.IsInfinity(bestSqr) || bestSqr > limitSqr) return false;

            signedDistance = Mathf.Sqrt(bestSqr);
            return true;
        }
        #endregion
    }
}