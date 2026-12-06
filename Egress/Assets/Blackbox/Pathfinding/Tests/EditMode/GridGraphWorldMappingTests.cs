using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using NUnit.Framework;
using UnityEngine;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class GridGraphWorldMappingTests {
        private static GridGraph Make(int width, int depth, float size = 1f, Vector3 origin = default,
            Quaternion? rotation = null) =>
            new GridGraph(new GridSettings(width, depth, size, origin, rotation));

        private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = 1e-4f) =>
            Assert.LessOrEqual((expected - actual).magnitude, tolerance, $"Expected {expected} but was {actual}");

        #region Cell Centres
        [Test]
        public void CellCenter_UnitGrid_AtOrigin() {
            GridGraph graph = Make(4, 3);

            AssertNear(new Vector3(0.5f, 0f, 0.5f), graph.CellCenterToWorld(new GridCoord(0, 0)));
            AssertNear(new Vector3(3.5f, 0f, 2.5f), graph.CellCenterToWorld(new GridCoord(3, 2)));
        }

        [Test]
        public void CellCenter_RespectsNodeSize() {
            GridGraph graph = Make(4, 4, 2f);
            AssertNear(new Vector3(3f, 0f, 3f), graph.CellCenterToWorld(new GridCoord(1, 1)));
        }

        [Test]
        public void CellCenter_RespectsOriginAndHeight() {
            GridGraph graph = Make(4, 3, 1f, new Vector3(10f, 5f, -4f));
            AssertNear(new Vector3(10.5f, 7f, -3.5f), graph.CellCenterToWorld(new GridCoord(0, 0), 2f));
        }

        [Test]
        public void CellCenter_OutOfBounds_Throws() {
            GridGraph graph = Make(4, 3);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => graph.CellCenterToWorld(new GridCoord(4, 0)));
        }

        [Test]
        public void NodeIndexToWorld_UsesStoredNodeHeight() {
            GridGraph graph = Make(4, 3);
            int index = graph.ToIndex(new GridCoord(1, 1));
            graph.SetNode(index, new GraphNode { Walkable = true, Height = 2.5f });

            AssertNear(new Vector3(1.5f, 2.5f, 1.5f), graph.NodeIndexToWorld(index));
        }
        #endregion

        #region World -> Cell
        [TestCase(0.1f, 0.1f, 0, 0)]
        [TestCase(0.99f, 0.99f, 0, 0)]
        [TestCase(1.0f, 0.0f, 1, 0)]   // exact boundary belongs to the higher cell
        [TestCase(2.5f, 1.5f, 2, 1)]
        [TestCase(3.999f, 2.999f, 3, 2)]
        public void WorldToCoord_MapsPointsInsideGrid(float x, float z, int expectedX, int expectedZ) {
            GridGraph graph = Make(4, 3);

            Assert.IsTrue(graph.TryWorldToCoord(new Vector3(x, 0f, z), out GridCoord coord));
            Assert.AreEqual(new GridCoord(expectedX, expectedZ), coord);
        }

        [TestCase(-0.001f, 1f)]
        [TestCase(1f, -0.001f)]
        [TestCase(4.0f, 1f)]   // max edge is exclusive
        [TestCase(1f, 3.0f)]
        [TestCase(100f, 100f)]
        public void WorldToCoord_RejectsPointsOutsideGrid(float x, float z) {
            GridGraph graph = Make(4, 3);

            Assert.IsFalse(graph.TryWorldToCoord(new Vector3(x, 0f, z), out _));
            Assert.IsFalse(graph.TryWorldToIndex(new Vector3(x, 0f, z), out int index));
            Assert.AreEqual(-1, index);
        }

        [Test]
        public void WorldToCoord_IgnoresHeight() {
            GridGraph graph = Make(4, 3);

            Assert.IsTrue(graph.TryWorldToCoord(new Vector3(1.5f, 100f, 0.5f), out GridCoord high));
            Assert.IsTrue(graph.TryWorldToCoord(new Vector3(1.5f, -100f, 0.5f), out GridCoord low));
            Assert.AreEqual(new GridCoord(1, 0), high);
            Assert.AreEqual(new GridCoord(1, 0), low);
        }

        [TestCase(float.NaN, 0f, 0f)]
        [TestCase(0f, float.NaN, 0f)]
        [TestCase(0f, 0f, float.NaN)]
        [TestCase(float.PositiveInfinity, 0f, 0f)]
        [TestCase(0f, 0f, float.NegativeInfinity)]
        public void WorldToCoord_NonFiniteInput_ReturnsFalse(float x, float y, float z) {
            GridGraph graph = Make(4, 3);
            Assert.IsFalse(graph.TryWorldToCoord(new Vector3(x, y, z), out _));
        }

        [Test]
        public void WorldToCoord_RespectsOriginAndNodeSize() {
            GridGraph graph = Make(4, 4, 2f, new Vector3(10f, 0f, 10f));

            Assert.IsTrue(graph.TryWorldToCoord(new Vector3(11.9f, 0f, 10.1f), out GridCoord a));
            Assert.AreEqual(new GridCoord(0, 0), a);
            Assert.IsTrue(graph.TryWorldToCoord(new Vector3(12.0f, 0f, 10.1f), out GridCoord b));
            Assert.AreEqual(new GridCoord(1, 0), b);
            Assert.IsFalse(graph.TryWorldToCoord(new Vector3(9.9f, 0f, 11f), out _));
        }

        [Test]
        public void WorldToIndex_MatchesCoordThenIndex() {
            GridGraph graph = Make(4, 3);

            Assert.IsTrue(graph.TryWorldToIndex(new Vector3(2.5f, 0f, 1.5f), out int index));
            Assert.AreEqual(graph.ToIndex(new GridCoord(2, 1)), index);
        }
        #endregion

        #region Rotation
        [Test]
        public void RotatedGrid_Yaw90_PlacesCentresAsExpected() {
            // Unity yaw +90: local +X maps to world -Z, local +Z maps to world +X.
            GridGraph graph = Make(4, 3, 1f, Vector3.zero, Quaternion.Euler(0f, 90f, 0f));

            AssertNear(new Vector3(0.5f, 0f, -1.5f), graph.CellCenterToWorld(new GridCoord(1, 0)));
        }

        [TestCase(0f)]
        [TestCase(37f)]
        [TestCase(90f)]
        [TestCase(180f)]
        [TestCase(-120f)]
        public void RotatedGrid_EveryCellCentre_RoundTrips(float yaw) {
            GridGraph graph = Make(6, 5, 1.5f, new Vector3(3f, 1f, -2f), Quaternion.Euler(0f, yaw, 0f));

            for (int i = 0; i < graph.NodeCount; i++) {
                GridCoord expected = graph.IndexToCoord(i);
                Vector3 world = graph.CellCenterToWorld(expected);

                Assert.IsTrue(graph.TryWorldToCoord(world, out GridCoord actual), $"yaw {yaw}, cell {expected}");
                Assert.AreEqual(expected, actual, $"yaw {yaw}");
            }
        }

        [Test]
        public void RotatedGrid_PointOutsideFootprint_IsRejected() {
            GridGraph graph = Make(4, 3, 1f, Vector3.zero, Quaternion.Euler(0f, 90f, 0f));

            // Unrotated, (2.5, 0, 1.5) would be inside; the rotated footprint lies at -X-ward Z.
            Assert.IsFalse(graph.TryWorldToCoord(new Vector3(-2.5f, 0f, 1.5f), out _));
        }
        #endregion
    }
}