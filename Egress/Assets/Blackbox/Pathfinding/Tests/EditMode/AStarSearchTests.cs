using System;
using System.Linq;
using Blackbox.Pathfinding.Algorithms;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using Blackbox.Pathfinding.Requests;
using NUnit.Framework;
using static Blackbox.Pathfinding.Tests.EditMode.TestGrids;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class AStarSearchTests {
        private readonly AStarSearch search = new AStarSearch();

        #region Direct routes
        [Test]
        public void DirectRoute_OnOpenGrid_IsStraightLine() {
            GridGraph g = Open(5, 5);
            PathResult r = search.FindPath(g, At(g, 0, 0), At(g, 4, 0));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.IsTrue(r.IsSuccess);
            Assert.AreEqual(5, r.NodeIds.Count);
            Assert.AreEqual(4000, r.TotalCost);
            Assert.IsNull(r.FailureDetail);
            for (int i = 0; i < 5; i++) Assert.AreEqual(At(g, i, 0), r.NodeIds[i]);
        }

        [Test]
        public void DirectRoute_OnOpenGrid_UsesDiagonals() {
            GridGraph g = Open(5, 5);
            PathResult r = search.FindPath(g, At(g, 0, 0), At(g, 4, 4));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(5, r.NodeIds.Count);
            Assert.AreEqual(4 * GridGraph.DiagonalCost, r.TotalCost);
        }

        [Test]
        public void StartEqualsEnd_IsSingleNodeZeroCostPath() {
            GridGraph g = Open(3, 3);
            int n = At(g, 1, 1);
            PathResult r = search.FindPath(g, n, n);

            Assert.AreEqual(PathStatus.Success, r.Status);
            CollectionAssert.AreEqual(new[] { n }, r.NodeIds);
            Assert.AreEqual(0, r.TotalCost);
            Assert.AreEqual(0, r.NodesExpanded);
        }
        #endregion

        #region Obstacles
        [Test]
        public void RoutesAroundBlockedNodes() {
            Layout l = Parse(new[] {
                "S.#..",
                "..#..",
                ".....",
            });
            int goal = At(l.Graph, 4, 0);
            PathResult r = search.FindPath(l.Graph, l.Start, goal);

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.IsTrue(r.NodeIds.Contains(At(l.Graph, 2, 2)), "must pass through the only gap");
            foreach (int n in r.NodeIds) Assert.IsTrue(l.Graph.GetNode(n).Walkable);
            Assert.AreEqual(r.TotalCost, ValidatePathCost(l.Graph, r.NodeIds));
        }

        [Test]
        public void UnreachableDestination_ReturnsNoPath_WithExplicitFailure() {
            Layout l = Parse(new[] {
                "S.#..",
                "..#.G",
            });
            PathResult r = search.FindPath(l.Graph, l.Start, l.Goal);

            Assert.AreEqual(PathStatus.NoPath, r.Status);
            Assert.IsFalse(r.IsSuccess);
            Assert.AreEqual(0, r.NodeIds.Count);
            Assert.AreEqual(0, r.TotalCost);
            Assert.IsFalse(string.IsNullOrEmpty(r.FailureDetail));
        }

        [Test]
        public void EnclosedStart_ReturnsNoPath() {
            Layout l = Parse(new[] {
                ".#...",
                "#S#..",
                ".#..G",
            });
            Assert.AreEqual(PathStatus.NoPath, search.FindPath(l.Graph, l.Start, l.Goal).Status);
        }
        #endregion

        #region Diagonal rules
        [Test]
        public void FourWay_VersusEightWay_ChangesRouteLengthAndCost() {
            GridGraph eight = Open(4, 4);
            GridGraph four = Open(4, 4, GridConnectivity.FourWay);

            PathResult e = search.FindPath(eight, At(eight, 0, 0), At(eight, 3, 3));
            PathResult f = search.FindPath(four, At(four, 0, 0), At(four, 3, 3));

            Assert.AreEqual(4, e.NodeIds.Count);
            Assert.AreEqual(3 * GridGraph.DiagonalCost, e.TotalCost);
            Assert.AreEqual(7, f.NodeIds.Count);
            Assert.AreEqual(6000, f.TotalCost);
        }

        [Test]
        public void CornerCuttingDisallowed_ForcesLongWayAroundBlockedCorner() {
            Layout l = Parse(new[] {
                "S#",
                ".G",
            }, cornerCutting: false);
            PathResult r = search.FindPath(l.Graph, l.Start, l.Goal);

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(3, r.NodeIds.Count);
            Assert.AreEqual(2000, r.TotalCost);
        }

        [Test]
        public void CornerCuttingAllowed_TakesTheDiagonal() {
            Layout l = Parse(new[] {
                "S#",
                ".G",
            }, cornerCutting: true);
            PathResult r = search.FindPath(l.Graph, l.Start, l.Goal);

            Assert.AreEqual(2, r.NodeIds.Count);
            Assert.AreEqual(GridGraph.DiagonalCost, r.TotalCost);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothCornersBlocked_NeverSqueezesThrough(bool cornerCutting) {
            Layout l = Parse(new[] {
                "S#",
                "#G",
            }, cornerCutting: cornerCutting);
            Assert.AreEqual(PathStatus.NoPath, search.FindPath(l.Graph, l.Start, l.Goal).Status);
        }
        #endregion

        #region Invalid endpoints
        [TestCase(-1)]
        [TestCase(9)]
        public void InvalidStart_IsReportedWithoutThrowing(int start) {
            GridGraph g = Open(3, 3);
            PathResult r = search.FindPath(g, start, 0);

            Assert.AreEqual(PathStatus.InvalidStart, r.Status);
            Assert.AreEqual(0, r.NodeIds.Count);
        }

        [TestCase(-1)]
        [TestCase(9)]
        public void InvalidEnd_IsReportedWithoutThrowing(int end) {
            GridGraph g = Open(3, 3);
            Assert.AreEqual(PathStatus.InvalidEnd, search.FindPath(g, 0, end).Status);
        }

        [Test]
        public void BlockedEndpoints_AreReported() {
            GridGraph g = Open(3, 3);
            g.SetWalkable(0, false);
            g.SetWalkable(8, false);
            g.RecalculateConnections();

            Assert.AreEqual(PathStatus.StartBlocked, search.FindPath(g, 0, 4).Status);
            Assert.AreEqual(PathStatus.EndBlocked, search.FindPath(g, 4, 8).Status);
        }

        [Test]
        public void ForbiddenTagOnEndpoint_IsReportedAsBlocked() {
            GridGraph g = Open(3, 3);
            g.SetNode(8, new GraphNode { Walkable = true, Tag = 5 });
            g.SetNode(0, new GraphNode { Walkable = true, Tag = 5 });
            var filter = new PathfindingFilter().SetAllowed(5, false);

            Assert.AreEqual(PathStatus.EndBlocked, search.FindPath(g, 4, 8, filter).Status);
            Assert.AreEqual(PathStatus.StartBlocked, search.FindPath(g, 0, 4, filter).Status);
        }

        [Test]
        public void NullGraph_Throws() =>
            Assert.Throws<ArgumentNullException>(() => search.FindPath(null, 0, 1));
        #endregion

        #region Costs, penalties and filters
        [Test]
        public void NodePenalties_PushRouteAroundExpensiveTerrain() {
            Layout l = Parse(new[] {
                ".....",
                "S999G",
                ".....",
            });
            PathResult r = search.FindPath(l.Graph, l.Start, l.Goal);

            Assert.AreEqual(PathStatus.Success, r.Status);
            foreach (int n in r.NodeIds.Skip(1).Take(r.NodeIds.Count - 2))
                Assert.AreEqual(0, l.Graph.GetNode(n).Penalty, "route should avoid penalised nodes");
            Assert.AreEqual(2 * GridGraph.DiagonalCost + 2 * GridGraph.StraightCost, r.TotalCost);
            Assert.AreEqual(r.TotalCost, ValidatePathCost(l.Graph, r.NodeIds));
        }

        [Test]
        public void WithoutPenalties_SameLayoutGoesStraight() {
            Layout l = Parse(new[] {
                ".....",
                "S...G",
                ".....",
            });
            PathResult r = search.FindPath(l.Graph, l.Start, l.Goal);
            Assert.AreEqual(4000, r.TotalCost);
            Assert.AreEqual(5, r.NodeIds.Count);
        }

        [Test]
        public void PenaltyIsChargedOnEntering_NotOnStart() {
            GridGraph g = Open(3, 1);
            g.SetNode(0, new GraphNode { Walkable = true, Penalty = 7000 });
            g.SetNode(2, new GraphNode { Walkable = true, Penalty = 3000 });

            PathResult r = search.FindPath(g, 0, 2);
            Assert.AreEqual(2000 + 3000, r.TotalCost);
        }

        [Test]
        public void FilterTagPenalty_ChangesRoute() {
            Layout l = Parse(new[] {
                ".....",
                "S...G",
                ".....",
            });
            for (int x = 1; x <= 3; x++)
                l.Graph.SetNode(At(l.Graph, x, 1), new GraphNode { Walkable = true, Tag = 2 });
            var filter = new PathfindingFilter().SetPenalty(2, 5000);

            PathResult unfiltered = search.FindPath(l.Graph, l.Start, l.Goal);
            PathResult filtered = search.FindPath(l.Graph, l.Start, l.Goal, filter);

            Assert.AreEqual(4000, unfiltered.TotalCost);
            Assert.AreEqual(2 * GridGraph.DiagonalCost + 2 * GridGraph.StraightCost, filtered.TotalCost);
            Assert.AreEqual(filtered.TotalCost, ValidatePathCost(l.Graph, filtered.NodeIds, filter));
        }

        [Test]
        public void FilterForbiddenTag_RoutesAround_OrFailsWhenSealed() {
            Layout open = Parse(new[] {
                "S.#..",
                "..#.G",
                ".....",
            });
            // Make the wall passable-but-forbidden instead of blocked, with a gap below.
            open.Graph.SetNode(At(open.Graph, 2, 0), new GraphNode { Walkable = true, Tag = 9 });
            open.Graph.SetNode(At(open.Graph, 2, 1), new GraphNode { Walkable = true, Tag = 9 });
            open.Graph.RecalculateConnections();
            var filter = new PathfindingFilter().SetAllowed(9, false);

            PathResult around = search.FindPath(open.Graph, open.Start, open.Goal, filter);
            Assert.AreEqual(PathStatus.Success, around.Status);
            Assert.IsFalse(around.NodeIds.Contains(At(open.Graph, 2, 0)));
            Assert.IsFalse(around.NodeIds.Contains(At(open.Graph, 2, 1)));

            open.Graph.SetNode(At(open.Graph, 2, 2), new GraphNode { Walkable = true, Tag = 9 });
            Assert.AreEqual(PathStatus.NoPath, search.FindPath(open.Graph, open.Start, open.Goal, filter).Status);
        }

        [Test]
        public void HugePenalties_DoNotOverflowCost() {
            GridGraph g = Open(3, 1);
            g.SetNode(1, new GraphNode { Walkable = true, Penalty = int.MaxValue });
            g.SetNode(2, new GraphNode { Walkable = true, Penalty = int.MaxValue });

            PathResult r = search.FindPath(g, 0, 2);
            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(2L * int.MaxValue + 2000, r.TotalCost);
        }
        #endregion

        #region Reconstruction and optimality
        [TestCase(GridConnectivity.EightWay, false)]
        [TestCase(GridConnectivity.EightWay, true)]
        [TestCase(GridConnectivity.FourWay, false)]
        public void RandomGrids_MatchDijkstraOracle_AndPathsAreValid(GridConnectivity connectivity, bool cornerCutting) {
            var rng = new Random(2024);
            for (int trial = 0; trial < 150; trial++) {
                GridGraph g = Open(10, 8, connectivity, cornerCutting);
                for (int i = 0; i < g.NodeCount; i++) {
                    double roll = rng.NextDouble();
                    if (roll < 0.25) g.SetWalkable(i, false);
                    else if (roll < 0.45) g.SetNode(i, new GraphNode { Walkable = true, Penalty = rng.Next(1, 4000), Tag = (byte)rng.Next(0, 3) });
                }

                g.RecalculateConnections();
                var filter = trial % 3 == 0 ? new PathfindingFilter().SetPenalty(1, 1500).SetAllowed(2, false) : null;

                int start = rng.Next(g.NodeCount), goal = rng.Next(g.NodeCount);
                PathResult r = search.FindPath(g, start, goal, filter);

                bool startOk = g.GetNode(start).Walkable && (filter == null || filter.IsAllowed(g.GetNode(start).Tag));
                bool goalOk = g.GetNode(goal).Walkable && (filter == null || filter.IsAllowed(g.GetNode(goal).Tag));
                if (!startOk) { Assert.AreEqual(PathStatus.StartBlocked, r.Status); continue; }
                if (!goalOk) { Assert.AreEqual(PathStatus.EndBlocked, r.Status); continue; }

                long expected = OracleCost(g, start, goal, filter);
                if (expected < 0) {
                    Assert.AreEqual(PathStatus.NoPath, r.Status, $"trial {trial}");
                    continue;
                }

                Assert.AreEqual(PathStatus.Success, r.Status, $"trial {trial}");
                Assert.AreEqual(expected, r.TotalCost, $"trial {trial}: not the cheapest route");
                Assert.AreEqual(start, r.NodeIds[0]);
                Assert.AreEqual(goal, r.NodeIds[r.NodeIds.Count - 1]);
                Assert.AreEqual(r.TotalCost, ValidatePathCost(g, r.NodeIds, filter), $"trial {trial}: path invalid or mis-costed");
            }
        }
        #endregion

        #region Reuse and stale state
        [Test]
        public void RepeatedAndInterleavedSearches_MatchFreshSearchers() {
            var rng = new Random(7);
            GridGraph g = Open(12, 12);
            for (int i = 0; i < g.NodeCount; i++) if (rng.NextDouble() < 0.2) g.SetWalkable(i, false);
            g.RecalculateConnections();

            for (int trial = 0; trial < 60; trial++) {
                int a = rng.Next(g.NodeCount), b = rng.Next(g.NodeCount);
                PathResult reused = search.FindPath(g, a, b);
                PathResult fresh = new AStarSearch().FindPath(g, a, b);

                Assert.AreEqual(fresh.Status, reused.Status);
                Assert.AreEqual(fresh.TotalCost, reused.TotalCost);
                CollectionAssert.AreEqual(fresh.NodeIds.ToArray(), reused.NodeIds.ToArray());
            }
        }

        [Test]
        public void OneSearcher_HandlesGraphsOfDifferentSizes() {
            GridGraph small = Open(3, 3);
            GridGraph large = Open(20, 20);
            GridGraph small2 = Open(4, 2);

            Assert.AreEqual(PathStatus.Success, search.FindPath(small, 0, 8).Status);
            Assert.AreEqual(PathStatus.Success, search.FindPath(large, 0, 399).Status);
            PathResult r = search.FindPath(small2, 0, 7);
            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(4, r.NodeIds.Count);
        }

        [Test]
        public void GraphEditedBetweenSearches_UsesFreshData() {
            GridGraph g = Open(3, 1);
            Assert.AreEqual(PathStatus.Success, search.FindPath(g, 0, 2).Status);

            g.SetWalkable(1, false);
            g.RecalculateConnections();
            Assert.AreEqual(PathStatus.NoPath, search.FindPath(g, 0, 2).Status);

            g.SetWalkable(1, true);
            g.RecalculateConnections();
            Assert.AreEqual(PathStatus.Success, search.FindPath(g, 0, 2).Status);
        }

        [Test]
        public void StaleConnectionMask_NeverRoutesThroughUnwalkableNode() {
            GridGraph g = Open(3, 1);
            g.SetWalkable(1, false); // masks deliberately NOT recalculated

            Assert.AreEqual(PathStatus.NoPath, search.FindPath(g, 0, 2).Status);
        }
        #endregion

        #region Options
        [Test]
        public void HeuristicScaleZero_IsDijkstra_SameCostMoreExpansions() {
            GridGraph g = Open(15, 15);
            int a = At(g, 1, 1), b = At(g, 13, 9);

            PathResult astar = search.FindPath(g, a, b);
            PathResult dijkstra = search.FindPath(g, a, b, null, new AStarOptions { HeuristicScale = 0f });

            Assert.AreEqual(astar.TotalCost, dijkstra.TotalCost);
            Assert.Greater(dijkstra.NodesExpanded, astar.NodesExpanded);
        }

        [Test]
        public void WeightedHeuristic_ReturnsValidRoute_NeverCheaperThanOptimal() {
            var rng = new Random(99);
            GridGraph g = Open(14, 14);
            for (int i = 0; i < g.NodeCount; i++) {
                double roll = rng.NextDouble();
                if (roll < 0.2) g.SetWalkable(i, false);
                else if (roll < 0.4) g.SetNode(i, new GraphNode { Walkable = true, Penalty = rng.Next(1000, 6000) });
            }

            g.RecalculateConnections();
            var options = new AStarOptions { HeuristicScale = 3f };

            for (int trial = 0; trial < 40; trial++) {
                int a = rng.Next(g.NodeCount), b = rng.Next(g.NodeCount);
                if (!g.GetNode(a).Walkable || !g.GetNode(b).Walkable) continue;

                PathResult weighted = search.FindPath(g, a, b, null, options);
                long optimal = OracleCost(g, a, b);
                if (optimal < 0) { Assert.AreEqual(PathStatus.NoPath, weighted.Status); continue; }

                Assert.AreEqual(PathStatus.Success, weighted.Status);
                Assert.GreaterOrEqual(weighted.TotalCost, optimal);
                Assert.AreEqual(weighted.TotalCost, ValidatePathCost(g, weighted.NodeIds));
            }
        }

        [Test]
        public void ExpansionLimit_StopsWithExplicitStatus() {
            GridGraph g = Open(20, 20);
            PathResult r = search.FindPath(g, 0, 399, null, new AStarOptions { MaxExpandedNodes = 5 });

            Assert.AreEqual(PathStatus.SearchLimitReached, r.Status);
            Assert.AreEqual(5, r.NodesExpanded);
            Assert.AreEqual(0, r.NodeIds.Count);
        }

        [Test]
        public void InvalidOptions_Throw() {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AStarOptions { HeuristicScale = -1f });
            Assert.Throws<ArgumentOutOfRangeException>(() => new AStarOptions { HeuristicScale = float.NaN });
            Assert.Throws<ArgumentOutOfRangeException>(() => new AStarOptions { HeuristicScale = float.PositiveInfinity });
            Assert.Throws<ArgumentOutOfRangeException>(() => new AStarOptions { MaxExpandedNodes = -1 });
        }
        #endregion

        #region Graph contract
        private sealed class LineGraph : IPathGraph {
            public int BadNeighbor = -1;
            public int EdgeCost = 10;
            public int NodeCount => 3;
            public int MaxNeighbors => 2;
            public bool IsWalkable(int node) => true;
            public int GetPenalty(int node) => 0;
            public byte GetTag(int node) => 0;
            public int EstimateCost(int from, int to) => Math.Abs(from - to) * 10;

            public int GetNeighbors(int node, Span<Neighbor> buffer) {
                int count = 0;
                if (BadNeighbor != -1) buffer[count++] = new Neighbor(BadNeighbor, EdgeCost);
                if (node > 0) buffer[count++] = new Neighbor(node - 1, EdgeCost);
                if (node < 2 && count < 2) buffer[count++] = new Neighbor(node + 1, EdgeCost);
                return count;
            }
        }

        [Test]
        public void SearchWorksOnNonGridGraphs() {
            PathResult r = search.FindPath(new LineGraph(), 0, 2);
            Assert.AreEqual(PathStatus.Success, r.Status);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, r.NodeIds.ToArray());
            Assert.AreEqual(20, r.TotalCost);
        }

        [Test]
        public void GraphReturningInvalidNeighbour_ThrowsInvalidOperation() =>
            Assert.Throws<InvalidOperationException>(() => search.FindPath(new LineGraph { BadNeighbor = 42 }, 0, 2));

        [Test]
        public void GraphReturningNegativeCost_ThrowsInvalidOperation() =>
            Assert.Throws<InvalidOperationException>(() => search.FindPath(new LineGraph { EdgeCost = -5 }, 0, 2));
        #endregion
    }
}