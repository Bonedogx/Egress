using System;
using System.Linq;
using Blackbox.Pathfinding.Algorithms;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using Blackbox.Pathfinding.Requests;
using NUnit.Framework;
using UnityEngine;
using static Blackbox.Pathfinding.Tests.EditMode.TestGrids;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class PathSolverTests {
        private readonly PathSolver solver = new PathSolver();

        private static Vector3 Center(GridGraph g, int x, int z) => g.CellCenterToWorld(new GridCoord(x, z));

        private static void AssertNear(Vector3 expected, Vector3 actual) =>
            Assert.LessOrEqual((expected - actual).magnitude, 1e-4f, $"Expected {expected} but was {actual}");

        #region Basic mapping
        [Test]
        public void CellCentres_ProduceWaypointsAtNodeCentres() {
            GridGraph g = Open(5, 5);
            PathResult r = solver.Solve(g, new PathRequest(Center(g, 0, 0), Center(g, 4, 0)));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(5, r.Waypoints.Count);
            Assert.AreEqual(r.NodeIds.Count, r.Waypoints.Count);
            AssertNear(Center(g, 0, 0), r.Waypoints[0]);
            AssertNear(Center(g, 4, 0), r.Waypoints[4]);
            Assert.IsFalse(r.StartSnapped);
            Assert.IsFalse(r.EndSnapped);
            Assert.AreEqual(0, r.RequestId);
        }

        [Test]
        public void PointsInsideCells_MapToThatCell_AndHeightIsIgnored() {
            GridGraph g = Open(5, 5);
            PathResult r = solver.Solve(g, new PathRequest(new Vector3(0.2f, 50f, 0.8f), new Vector3(4.9f, -20f, 0.1f)));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(At(g, 0, 0), r.NodeIds[0]);
            Assert.AreEqual(At(g, 4, 0), r.NodeIds[r.NodeIds.Count - 1]);
            Assert.IsFalse(r.StartSnapped);
        }

        [Test]
        public void StartAndEndInSameCell_IsSingleWaypointPath() {
            GridGraph g = Open(3, 3);
            PathResult r = solver.Solve(g, new PathRequest(new Vector3(1.1f, 0f, 1.1f), new Vector3(1.9f, 0f, 1.9f)));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.AreEqual(1, r.Waypoints.Count);
            Assert.AreEqual(0, r.TotalCost);
        }

        [Test]
        public void OffsetAndRotatedGrid_WaypointsMatchNodePositions() {
            var g = new GridGraph(new GridSettings(6, 5, 1.5f, new Vector3(3f, 1f, -2f), Quaternion.Euler(0f, 30f, 0f)));
            PathResult r = solver.Solve(g, new PathRequest(Center(g, 0, 0), Center(g, 5, 4)));

            Assert.AreEqual(PathStatus.Success, r.Status);
            for (int i = 0; i < r.NodeIds.Count; i++) AssertNear(g.NodeIndexToWorld(r.NodeIds[i]), r.Waypoints[i]);
        }
        #endregion

        #region Snapping
        [Test]
        public void BlockedEndpoints_WithSnappingDisabled_AreReportedBlocked() {
            GridGraph g = Open(5, 5);
            g.SetWalkable(At(g, 0, 0), false);
            g.SetWalkable(At(g, 4, 4), false);
            g.RecalculateConnections();

            PathResult start = solver.Solve(g, new PathRequest(Center(g, 0, 0), Center(g, 2, 2), snapRadiusNodes: 0f));
            PathResult end = solver.Solve(g, new PathRequest(Center(g, 2, 2), Center(g, 4, 4), snapRadiusNodes: 0f));

            Assert.AreEqual(PathStatus.StartBlocked, start.Status);
            Assert.AreEqual(PathStatus.EndBlocked, end.Status);
            Assert.AreEqual(0, start.Waypoints.Count);
        }

        [Test]
        public void BlockedStart_SnapsToNearestWalkable_AndReportsIt() {
            GridGraph g = Open(5, 5);
            g.SetWalkable(At(g, 2, 2), false);
            g.RecalculateConnections();

            PathResult r = solver.Solve(g, new PathRequest(Center(g, 2, 2), Center(g, 4, 4)));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.IsTrue(r.StartSnapped);
            Assert.IsFalse(r.EndSnapped);
            Assert.AreEqual(At(g, 2, 1), r.NodeIds[0], "ties go to the lowest node index");
        }

        [Test]
        public void Snapping_PicksTheClosestCell_NotJustAnyNeighbour() {
            GridGraph g = Open(5, 5);
            g.SetWalkable(At(g, 2, 2), false);
            g.RecalculateConnections();

            // Inside the blocked cell but close to its +X edge.
            PathResult r = solver.Solve(g, new PathRequest(new Vector3(2.9f, 0f, 2.5f), Center(g, 4, 4)));

            Assert.IsTrue(r.StartSnapped);
            Assert.AreEqual(At(g, 3, 2), r.NodeIds[0]);
        }

        [Test]
        public void PointOutsideGrid_WithinRadius_Snaps_BeyondRadius_IsInvalid() {
            GridGraph g = Open(5, 5);

            PathResult near = solver.Solve(g, new PathRequest(new Vector3(-0.5f, 0f, 2.5f), Center(g, 4, 2)));
            Assert.AreEqual(PathStatus.Success, near.Status);
            Assert.IsTrue(near.StartSnapped);
            Assert.AreEqual(At(g, 0, 2), near.NodeIds[0]);

            PathResult farStart = solver.Solve(g, new PathRequest(new Vector3(-5f, 0f, 2.5f), Center(g, 4, 2)));
            Assert.AreEqual(PathStatus.InvalidStart, farStart.Status);

            PathResult farEnd = solver.Solve(g, new PathRequest(Center(g, 0, 0), new Vector3(2.5f, 0f, 40f)));
            Assert.AreEqual(PathStatus.InvalidEnd, farEnd.Status);
        }

        [Test]
        public void SnapRadius_IsMeasuredInNodeSpacings() {
            var g = new GridGraph(new GridSettings(5, 5, 2f)); // 2-unit cells
            g.SetWalkable(At(g, 2, 2), false);
            g.RecalculateConnections();
            Vector3 blockedCentre = Center(g, 2, 2);

            PathResult wide = solver.Solve(g, new PathRequest(blockedCentre, Center(g, 4, 4), snapRadiusNodes: 1.5f));
            PathResult tight = solver.Solve(g, new PathRequest(blockedCentre, Center(g, 4, 4), snapRadiusNodes: 0.4f));

            Assert.AreEqual(PathStatus.Success, wide.Status);
            Assert.IsTrue(wide.StartSnapped);
            Assert.AreEqual(PathStatus.StartBlocked, tight.Status);
        }

        [Test]
        public void Snapping_RespectsTheFilter() {
            GridGraph g = Open(5, 5);
            g.SetNode(At(g, 2, 2), new GraphNode { Walkable = true, Tag = 5 });
            g.SetNode(At(g, 2, 1), new GraphNode { Walkable = true, Tag = 5 });
            g.RecalculateConnections();
            var filter = new PathfindingFilter().SetAllowed(5, false);

            PathResult r = solver.Solve(g, new PathRequest(Center(g, 2, 2), Center(g, 4, 4), filter: filter));

            Assert.AreEqual(PathStatus.Success, r.Status);
            Assert.IsTrue(r.StartSnapped);
            Assert.AreEqual(At(g, 1, 2), r.NodeIds[0], "nearest allowed cell once the lowest-index neighbour is filtered out");
        }

        [Test]
        public void Snapping_NeverLandsOnUnwalkableNodes_AndHonoursTheRadius() {
            GridGraph g = Open(7, 7);
            for (int z = 2; z <= 4; z++) for (int x = 2; x <= 4; x++) g.SetWalkable(At(g, x, z), false);
            g.RecalculateConnections();
            Vector3 centre = Center(g, 3, 3);

            PathResult tight = solver.Solve(g, new PathRequest(centre, Center(g, 6, 6), snapRadiusNodes: 1f));
            PathResult wide = solver.Solve(g, new PathRequest(centre, Center(g, 6, 6), snapRadiusNodes: 2f));

            Assert.AreEqual(PathStatus.StartBlocked, tight.Status);
            Assert.AreEqual(PathStatus.Success, wide.Status);
            Assert.AreEqual(At(g, 3, 1), wide.NodeIds[0]);
            Assert.IsTrue(g.GetNode(wide.NodeIds[0]).Walkable);
        }

        [Test]
        public void NonFinitePositions_AreInvalid_EvenWithSnapping() {
            GridGraph g = Open(5, 5);
            Vector3 ok = Center(g, 1, 1);

            Assert.AreEqual(PathStatus.InvalidStart, solver.Solve(g, new PathRequest(new Vector3(float.NaN, 0f, 0f), ok)).Status);
            Assert.AreEqual(PathStatus.InvalidEnd, solver.Solve(g, new PathRequest(ok, new Vector3(0f, float.PositiveInfinity, 0f))).Status);
        }
        #endregion

        #region Search results pass through
        [Test]
        public void NoPath_IsPassedThrough_WithoutRouteDetails() {
            Layout l = Parse(new[] {
                "S.#..",
                "..#.G",
            });
            PathResult r = solver.Solve(l.Graph, new PathRequest(Center(l.Graph, 0, 0), Center(l.Graph, 4, 1)));

            Assert.AreEqual(PathStatus.NoPath, r.Status);
            Assert.AreEqual(0, r.Waypoints.Count);
            Assert.IsFalse(r.StartSnapped);
            Assert.IsFalse(r.EndSnapped);
        }

        [Test]
        public void FilterAndOptions_AreForwardedToTheSearch() {
            Layout l = Parse(new[] {
                ".....",
                "S...G",
                ".....",
            });
            for (int x = 1; x <= 3; x++) l.Graph.SetNode(At(l.Graph, x, 1), new GraphNode { Walkable = true, Tag = 2 });
            var filter = new PathfindingFilter().SetPenalty(2, 5000);
            Vector3 a = Center(l.Graph, 0, 1), b = Center(l.Graph, 4, 1);

            Assert.AreEqual(4000, solver.Solve(l.Graph, new PathRequest(a, b)).TotalCost);
            Assert.AreEqual(2 * GridGraph.DiagonalCost + 2 * GridGraph.StraightCost,
                solver.Solve(l.Graph, new PathRequest(a, b, filter: filter)).TotalCost);

            PathResult limited = solver.Solve(l.Graph, new PathRequest(a, b, options: new AStarOptions { MaxExpandedNodes = 1 }));
            Assert.AreEqual(PathStatus.SearchLimitReached, limited.Status);
        }

        [Test]
        public void NullArguments_Throw() {
            GridGraph g = Open(3, 3);
            Assert.Throws<ArgumentNullException>(() => solver.Solve(null, new PathRequest(Vector3.zero, Vector3.zero)));
            Assert.Throws<ArgumentNullException>(() => solver.Solve(g, null));
        }
        #endregion

        #region Request and result types
        [Test]
        public void PathRequest_ValidatesSnapRadius_AndExposesDefaults() {
            var request = new PathRequest(Vector3.zero, Vector3.one);
            Assert.AreEqual(0, request.Priority);
            Assert.IsNull(request.Filter);
            Assert.IsNull(request.Options);
            Assert.AreEqual(PathRequest.DefaultSnapRadiusNodes, request.SnapRadiusNodes);

            Assert.Throws<ArgumentOutOfRangeException>(() => new PathRequest(Vector3.zero, Vector3.one, snapRadiusNodes: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PathRequest(Vector3.zero, Vector3.one, snapRadiusNodes: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PathRequest(Vector3.zero, Vector3.one, snapRadiusNodes: float.PositiveInfinity));
        }

        [Test]
        public void PathResult_WithMethods_CopyAndValidate() {
            PathResult baseResult = PathResult.Success(new[] { 3, 4 }, 1000, 2);
            Assert.AreEqual(0, baseResult.Waypoints.Count);
            Assert.AreEqual(0, baseResult.RequestId);

            PathResult detailed = baseResult
                .WithRouteDetails(new[] { Vector3.zero, Vector3.one }, true, false)
                .WithRequestId(9);

            Assert.AreEqual(9, detailed.RequestId);
            Assert.IsTrue(detailed.StartSnapped);
            Assert.IsFalse(detailed.EndSnapped);
            Assert.AreEqual(2, detailed.Waypoints.Count);
            Assert.AreEqual(1000, detailed.TotalCost);
            CollectionAssert.AreEqual(new[] { 3, 4 }, detailed.NodeIds.ToArray());

            Assert.Throws<ArgumentException>(() => baseResult.WithRouteDetails(new[] { Vector3.zero }, false, false));
            Assert.Throws<ArgumentException>(() => baseResult.WithRouteDetails(null, false, false));
        }
        #endregion
    }
}