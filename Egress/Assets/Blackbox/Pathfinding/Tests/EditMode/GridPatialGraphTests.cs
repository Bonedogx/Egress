using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using NUnit.Framework;
using UnityEngine;
using static Blackbox.Pathfinding.Tests.EditMode.TestGrids;

namespace Blackbox.Pathfinding.Tests.EditMode {
    /// <summary>Checks GridGraph's ISpatialGraph implementation.</summary>
    public class GridSpatialGraphTests {
        [Test]
        public void NodeSpacing_IsNodeSize_AndPositionsMatchWorldConversion() {
            var g = new GridGraph(new GridSettings(4, 4, 2.5f, new Vector3(1f, 2f, 3f)));
            Assert.AreEqual(2.5f, g.NodeSpacing);
            Assert.AreEqual(g.NodeIndexToWorld(5), g.GetNodePosition(5));

            Assert.IsTrue(g.TryGetNode(g.GetNodePosition(7), out int index));
            Assert.AreEqual(7, index);
            Assert.IsFalse(g.TryGetNode(new Vector3(-50f, 0f, 0f), out _));
        }

        [Test]
        public void Nearest_AtZeroDistance_ReturnsOnlyAContainingWalkableCell() {
            GridGraph g = Open(3, 3);
            Assert.IsTrue(g.TryFindNearestTraversableNode(new Vector3(1.5f, 0f, 1.5f), 0f, null, out int index));
            Assert.AreEqual(At(g, 1, 1), index);

            g.SetWalkable(At(g, 1, 1), false);
            Assert.IsFalse(g.TryFindNearestTraversableNode(new Vector3(1.5f, 0f, 1.5f), 0f, null, out int none));
            Assert.AreEqual(-1, none);
        }

        [Test]
        public void Nearest_RadiusBoundary_IsInclusive() {
            GridGraph g = Open(5, 1);
            for (int x = 1; x <= 3; x++) g.SetWalkable(At(g, x, 0), false);

            // From the centre of cell 2 the nearest walkable centres (0 and 4) are exactly 2 units away.
            Vector3 centre = new Vector3(2.5f, 0f, 0.5f);
            Assert.IsTrue(g.TryFindNearestTraversableNode(centre, 2f, null, out int index));
            Assert.AreEqual(At(g, 0, 0), index, "tie between both ends goes to the lowest index");
            Assert.IsFalse(g.TryFindNearestTraversableNode(centre, 1.9f, null, out _));
        }

        [Test]
        public void Nearest_FarOutsideGrid_OrBadInput_ReturnsFalse() {
            GridGraph g = Open(4, 4);

            Assert.IsFalse(g.TryFindNearestTraversableNode(new Vector3(100f, 0f, 100f), 3f, null, out _));
            Assert.IsFalse(g.TryFindNearestTraversableNode(new Vector3(-100f, 0f, 2f), 3f, null, out _));
            Assert.IsFalse(g.TryFindNearestTraversableNode(new Vector3(float.NaN, 0f, 0f), 3f, null, out _));
            Assert.IsFalse(g.TryFindNearestTraversableNode(Vector3.zero, -1f, null, out _));
            Assert.IsFalse(g.TryFindNearestTraversableNode(Vector3.zero, float.NaN, null, out _));
            Assert.IsFalse(g.TryFindNearestTraversableNode(Vector3.zero, float.PositiveInfinity, null, out _));
        }

        [Test]
        public void Nearest_WithNoTraversableCells_ReturnsFalse() {
            GridGraph g = Open(3, 3);
            for (int i = 0; i < g.NodeCount; i++) g.SetWalkable(i, false);
            Assert.IsFalse(g.TryFindNearestTraversableNode(new Vector3(1.5f, 0f, 1.5f), 10f, null, out _));
        }

        [Test]
        public void Nearest_OnRotatedGrid_FindsExpectedCell() {
            var g = new GridGraph(new GridSettings(5, 5, 1f, new Vector3(2f, 0f, 2f), Quaternion.Euler(0f, 90f, 0f)));
            g.SetWalkable(At(g, 2, 2), false);

            Vector3 blockedCentre = g.CellCenterToWorld(new GridCoord(2, 2));
            Assert.IsTrue(g.TryFindNearestTraversableNode(blockedCentre, 1.5f, null, out int index));
            Assert.AreEqual(At(g, 2, 1), index);
        }
    }
}