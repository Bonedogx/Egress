using System;
using Blackbox.Pathfinding.Algorithms;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using Blackbox.Pathfinding.Requests;
using NUnit.Framework;
using static Blackbox.Pathfinding.Tests.EditMode.TestGrids;

namespace Blackbox.Pathfinding.Tests.EditMode {
    /// <summary>Partial connection recalculation and the step-height limit of GridGraph.</summary>
    public class GridGraphUpdateTests {
        // With a 0.5 step limit: 0 <-> 0.3 is a legal step, 0 <-> 0.9 and 0.3 <-> 0.9 are not.
        private static readonly float[] Heights = { 0f, 0.3f, 0.9f };

        #region Helpers
        private static GridGraph Make(int width, int depth, GridConnectivity connectivity = GridConnectivity.EightWay,
            bool cornerCutting = false, float maxStep = float.PositiveInfinity) =>
            new GridGraph(new GridSettings(width, depth, 1f, connectivity: connectivity,
                allowCornerCutting: cornerCutting, maxStepHeight: maxStep));

        /// <summary>A 1-row graph whose node heights are given, with connections already rebuilt.</summary>
        private static GridGraph Line(float maxStep, params float[] heights) {
            GridGraph g = Make(heights.Length, 1, maxStep: maxStep);
            for (int i = 0; i < heights.Length; i++) g.SetNode(i, new GraphNode { Walkable = true, Height = heights[i] });
            g.RecalculateConnections();
            return g;
        }

        /// <summary>Same settings and node data, but every mask rebuilt from scratch: the reference answer.</summary>
        private static GridGraph FullyRecalculatedCopy(GridGraph source) {
            var copy = new GridGraph(source.Settings);
            for (int i = 0; i < source.NodeCount; i++) copy.SetNode(i, source.GetNode(i));
            copy.RecalculateConnections();
            return copy;
        }

        private static void AssertMasksMatchFullRecalculation(GridGraph g, string context) {
            GridGraph reference = FullyRecalculatedCopy(g);
            for (int i = 0; i < g.NodeCount; i++)
                Assert.AreEqual(reference.GetNode(i).ConnectionMask, g.GetNode(i).ConnectionMask, $"{context}, node {i}");
        }

        private static void Randomise(GridGraph g, Random rng, int x0, int z0, int x1, int z1) {
            for (int z = z0; z <= z1; z++) {
                for (int x = x0; x <= x1; x++) {
                    g.SetNode(At(g, x, z), new GraphNode {
                        Walkable = rng.NextDouble() > 0.3,
                        Height = Heights[rng.Next(Heights.Length)]
                    });
                }
            }
        }
        #endregion

        #region Partial recalculation
        [TestCase(GridConnectivity.EightWay, false)]
        [TestCase(GridConnectivity.EightWay, true)]
        [TestCase(GridConnectivity.FourWay, false)]
        public void PartialRecalculation_MatchesAFullRecalculation_AfterRandomEdits(GridConnectivity connectivity, bool cornerCutting) {
            var rng = new Random(4242);

            for (int trial = 0; trial < 80; trial++) {
                // Alternate between a step limit and no limit so both code paths are covered.
                float maxStep = trial % 2 == 0 ? 0.5f : float.PositiveInfinity;
                GridGraph g = Make(9, 7, connectivity, cornerCutting, maxStep);

                for (int round = 0; round < 3; round++) {
                    int x0 = rng.Next(g.Width), x1 = rng.Next(x0, g.Width);
                    int z0 = rng.Next(g.Depth), z1 = rng.Next(z0, g.Depth);

                    Randomise(g, rng, x0, z0, x1, z1);
                    g.RecalculateConnections(new GridCoord(x0, z0), new GridCoord(x1, z1));

                    AssertMasksMatchFullRecalculation(g, $"trial {trial}, round {round}");
                }
            }
        }

        [Test]
        public void PartialRecalculation_TouchesOnlyTheRegionAndOneCellAround() {
            GridGraph g = Make(7, 7);
            g.SetWalkable(At(g, 1, 1), false);
            g.SetWalkable(At(g, 5, 5), false);

            g.RecalculateConnections(new GridCoord(1, 1), new GridCoord(1, 1));

            Assert.IsFalse(g.HasConnection(At(g, 2, 1), 3), "next to the edit: updated");
            Assert.IsFalse(g.HasConnection(At(g, 2, 2), 6), "diagonal neighbour of the edit: updated");
            Assert.IsTrue(g.HasConnection(At(g, 4, 5), 1), "far from the edit: still stale until its own region is rebuilt");

            g.RecalculateConnections(new GridCoord(5, 5), new GridCoord(5, 5));
            Assert.IsFalse(g.HasConnection(At(g, 4, 5), 1));
        }

        [Test]
        public void RectangleOverload_ClampsToTheGrid_AndAcceptsReversedCorners() {
            GridGraph g = Make(5, 5);
            g.SetWalkable(At(g, 2, 2), false);

            // Reversed, enormous corners: must not overflow and must cover the whole grid.
            g.RecalculateConnections(new GridCoord(int.MaxValue, int.MaxValue), new GridCoord(int.MinValue, int.MinValue));

            AssertMasksMatchFullRecalculation(g, "whole-grid rectangle");
            Assert.IsFalse(g.HasConnection(At(g, 1, 2), 1));
        }

        [Test]
        public void RectangleEntirelyOutsideTheGrid_DoesNothing() {
            GridGraph g = Make(5, 5);
            g.SetWalkable(At(g, 2, 2), false);

            Assert.DoesNotThrow(() => g.RecalculateConnections(new GridCoord(100, 100), new GridCoord(200, 200)));
            Assert.DoesNotThrow(() => g.RecalculateConnections(new GridCoord(-50, 0), new GridCoord(-10, 4)));

            Assert.IsTrue(g.HasConnection(At(g, 1, 2), 1), "nothing was rebuilt, so the mask is still stale");
        }
        #endregion

        #region Step height
        [Test]
        public void StepHeight_DisconnectsNodesAboveTheLimit_InBothDirections() {
            GridGraph g = Line(0.5f, 0f, 0.4f, 1.0f);

            Assert.IsTrue(g.HasConnection(0, 1), "0 -> 0.4 is within 0.5");
            Assert.IsTrue(g.HasConnection(1, 3), "and back again");
            Assert.IsFalse(g.HasConnection(1, 1), "0.4 -> 1.0 is 0.6, above the limit");
            Assert.IsFalse(g.HasConnection(2, 3), "and back again");
        }

        [Test]
        public void StepHeight_ExactlyAtTheLimit_IsConnected() {
            GridGraph g = Line(0.5f, 0f, 0.5f);
            Assert.IsTrue(g.HasConnection(0, 1));
        }

        [Test]
        public void StepHeight_DefaultIsNoLimit() {
            GridGraph g = Line(float.PositiveInfinity, 0f, 1000f);
            Assert.IsTrue(g.HasConnection(0, 1));
        }

        [Test]
        public void StepHeight_AppliesToDiagonals() {
            // 2x2 grid, all walkable; only the diagonal pair (0,0) / (1,1) differs by more than the limit.
            GridGraph g = Make(2, 2, maxStep: 0.5f);
            g.SetNode(At(g, 1, 1), new GraphNode { Walkable = true, Height = 2f });
            g.SetNode(At(g, 1, 0), new GraphNode { Walkable = true, Height = 0.2f });
            g.SetNode(At(g, 0, 1), new GraphNode { Walkable = true, Height = 0.2f });
            g.RecalculateConnections();

            Assert.IsFalse(g.HasConnection(At(g, 0, 0), 4), "0 -> 2 is a cliff");
            Assert.IsTrue(g.HasConnection(At(g, 0, 0), 1), "0 -> 0.2 is fine");
        }

        [Test]
        public void StepHeight_KeepsConnectionsSymmetric_OnRandomTerrain() {
            var rng = new Random(9);

            for (int trial = 0; trial < 50; trial++) {
                GridGraph g = Make(8, 6, maxStep: 0.5f);
                Randomise(g, rng, 0, 0, g.Width - 1, g.Depth - 1);
                g.RecalculateConnections();

                for (int i = 0; i < g.NodeCount; i++) {
                    for (int d = 0; d < GridDirections.Count; d++) {
                        if (!g.HasConnection(i, d)) continue;
                        Assert.IsTrue(g.TryGetNeighbor(i, d, out int n));
                        Assert.IsTrue(g.HasConnection(n, GridDirections.Opposite(d)), $"trial {trial}: {i} -> {n} is one-way");
                    }
                }
            }
        }

        [Test]
        public void Search_RespectsStepHeight() {
            var search = new AStarSearch();

            GridGraph cliff = Line(0.5f, 0f, 0.4f, 1.0f);
            Assert.AreEqual(PathStatus.NoPath, search.FindPath(cliff, 0, 2).Status);

            GridGraph ramp = Line(1.0f, 0f, 0.4f, 1.0f);
            PathResult result = search.FindPath(ramp, 0, 2);
            Assert.AreEqual(PathStatus.Success, result.Status);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, result.NodeIds);
        }
        #endregion
    }
}