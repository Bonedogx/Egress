using System;
using System.Collections.Generic;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using Blackbox.Pathfinding.Requests;
using NUnit.Framework;
using UnityEngine;
using static Blackbox.Pathfinding.Tests.EditMode.TestGrids;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class PathRequestManagerTests {
        private GridGraph graph;
        private PathRequestManager manager;
        private List<PathResult> results;

        [SetUp]
        public void SetUp() {
            graph = Open(8, 8);
            manager = new PathRequestManager(graph);
            results = new List<PathResult>();
        }

        private Vector3 C(int x, int z) => graph.CellCenterToWorld(new GridCoord(x, z));
        private PathRequest Req(int priority = 0) => new PathRequest(C(0, 0), C(7, 7), priority);
        private void Collect(PathResult r) => results.Add(r);

        #region Submission and delivery
        [Test]
        public void Request_ReturnsValidHandle_AndDoesNotInvokeCallbackSynchronously() {
            RequestHandle handle = manager.Request(Req(), Collect);

            Assert.IsTrue(handle.IsValid);
            Assert.IsTrue(manager.IsPending(handle));
            Assert.AreEqual(1, manager.PendingCount);
            Assert.AreEqual(0, results.Count);
        }

        [Test]
        public void Process_DeliversResult_TaggedWithTheRequestId() {
            RequestHandle handle = manager.Request(Req(), Collect);

            Assert.AreEqual(1, manager.Process(10));

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual(PathStatus.Success, results[0].Status);
            Assert.AreEqual(handle.Id, results[0].RequestId);
            Assert.AreEqual(0, manager.PendingCount);
            Assert.IsFalse(manager.IsPending(handle));
        }

        [Test]
        public void HandlesAreUniqueAndInvalidDefaultIsRejected() {
            RequestHandle a = manager.Request(Req(), Collect);
            RequestHandle b = manager.Request(Req(), Collect);

            Assert.AreNotEqual(a, b);
            Assert.IsFalse(default(RequestHandle).IsValid);
            Assert.IsFalse(manager.IsPending(default));
        }

        [Test]
        public void ResultsMatchDirectSolving() {
            var solver = new PathSolver();
            PathRequest request = new PathRequest(C(1, 6), C(6, 1));
            PathResult expected = solver.Solve(graph, request);

            manager.Request(request, Collect);
            manager.Process(1);

            Assert.AreEqual(expected.TotalCost, results[0].TotalCost);
            CollectionAssert.AreEqual(expected.NodeIds, results[0].NodeIds);
        }

        [Test]
        public void NullArguments_AndBadBudget_Throw() {
            Assert.Throws<ArgumentNullException>(() => manager.Request(null, Collect));
            Assert.Throws<ArgumentNullException>(() => manager.Request(Req(), null));
            Assert.Throws<ArgumentOutOfRangeException>(() => manager.Process(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => manager.Process(-3));
        }
        #endregion

        #region Budget and priority
        [Test]
        public void Budget_LimitsRequestsSolvedPerCall() {
            for (int i = 0; i < 5; i++) manager.Request(Req(), Collect);

            Assert.AreEqual(2, manager.Process(2));
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(3, manager.PendingCount);

            Assert.AreEqual(3, manager.Process(100));
            Assert.AreEqual(5, results.Count);
            Assert.AreEqual(0, manager.Process(100));
        }

        [Test]
        public void HigherPriority_IsSolvedFirst_EqualPriorityIsFifo() {
            var order = new List<string>();
            manager.Request(Req(0), _ => order.Add("low-1"));
            manager.Request(Req(5), _ => order.Add("high-1"));
            manager.Request(Req(0), _ => order.Add("low-2"));
            manager.Request(Req(5), _ => order.Add("high-2"));
            manager.Request(Req(2), _ => order.Add("mid"));

            manager.Process(10);

            CollectionAssert.AreEqual(new[] { "high-1", "high-2", "mid", "low-1", "low-2" }, order);
        }
        #endregion

        #region Cancellation
        [Test]
        public void Cancel_RemovesRequest_AndDeliversOneCancelledResultOnNextProcess() {
            RequestHandle handle = manager.Request(Req(), Collect);

            Assert.IsTrue(manager.Cancel(handle));
            Assert.IsFalse(manager.IsPending(handle));
            Assert.AreEqual(0, manager.PendingCount);
            Assert.AreEqual(0, results.Count, "never delivered from Cancel itself");

            Assert.AreEqual(0, manager.Process(5), "cancellation does not count as a solved request");
            Assert.AreEqual(1, results.Count);
            Assert.AreEqual(PathStatus.Cancelled, results[0].Status);
            Assert.AreEqual(handle.Id, results[0].RequestId);

            manager.Process(5);
            Assert.AreEqual(1, results.Count, "exactly one callback per request");
        }

        [Test]
        public void Cancel_DoesNotConsumeBudget() {
            RequestHandle cancelledHandle = manager.Request(Req(), Collect);
            manager.Request(Req(), Collect);
            manager.Cancel(cancelledHandle);

            Assert.AreEqual(1, manager.Process(1));
            Assert.AreEqual(2, results.Count);
            Assert.AreEqual(PathStatus.Cancelled, results[0].Status);
            Assert.AreEqual(PathStatus.Success, results[1].Status);
        }

        [Test]
        public void Cancel_IsRejected_ForUnknownSolvedOrAlreadyCancelledHandles() {
            RequestHandle done = manager.Request(Req(), Collect);
            manager.Process(1);
            RequestHandle twice = manager.Request(Req(), Collect);
            manager.Cancel(twice);

            Assert.IsFalse(manager.Cancel(done));
            Assert.IsFalse(manager.Cancel(twice));
            Assert.IsFalse(manager.Cancel(default));
            Assert.IsFalse(manager.Cancel(new RequestHandle(9999)));
        }

        [Test]
        public void CancelledRequest_IsNeverSolved() {
            // If it were solved, the blocked graph would make it report a different status.
            RequestHandle handle = manager.Request(Req(), Collect);
            manager.Cancel(handle);
            manager.Graph = null;

            manager.Process(5);
            Assert.AreEqual(PathStatus.Cancelled, results[0].Status);
        }
        #endregion

        #region Graph handling
        [Test]
        public void NoGraph_CompletesWithGraphNotReady() {
            manager.Graph = null;
            manager.Request(Req(), Collect);
            manager.Process(5);

            Assert.AreEqual(PathStatus.GraphNotReady, results[0].Status);
            Assert.IsFalse(string.IsNullOrEmpty(results[0].FailureDetail));
        }

        [Test]
        public void GraphAssignedLater_IsUsedForNewRequests() {
            var empty = new PathRequestManager();
            empty.Request(Req(), Collect);
            empty.Process(5);
            Assert.AreEqual(PathStatus.GraphNotReady, results[0].Status);

            empty.Graph = graph;
            empty.Request(Req(), Collect);
            empty.Process(5);
            Assert.AreEqual(PathStatus.Success, results[1].Status);
        }

        [Test]
        public void Request_UsesTheGraphAsItIsWhenSolved_NotWhenSubmitted() {
            manager.Request(new PathRequest(C(0, 0), C(7, 7), snapRadiusNodes: 0f), Collect);

            graph.SetWalkable(At(graph, 7, 7), false);
            graph.RecalculateConnections();
            manager.Process(5);

            Assert.AreEqual(PathStatus.EndBlocked, results[0].Status);
        }
        #endregion

        #region Re-entrancy and failures
        [Test]
        public void Callbacks_CanSubmitAndCancelRequests() {
            var order = new List<string>();
            RequestHandle victim = default;

            manager.Request(Req(10), _ => {
                order.Add("first");
                manager.Request(Req(0), __ => order.Add("spawned"));
                manager.Cancel(victim);
            });
            victim = manager.Request(Req(0), r => order.Add("victim:" + r.Status));

            manager.Process(10);

            CollectionAssert.AreEqual(new[] { "first", "victim:Cancelled", "spawned" }, order);
            Assert.AreEqual(0, manager.PendingCount);
        }

        [Test]
        public void ThrowingCallback_PropagatesButLeavesManagerConsistent() {
            manager.Request(Req(10), _ => throw new InvalidOperationException("boom"));
            manager.Request(Req(0), Collect);

            Assert.Throws<InvalidOperationException>(() => manager.Process(5));
            Assert.AreEqual(1, manager.PendingCount, "the failing request is gone; the other is still queued");

            manager.Process(5);
            Assert.AreEqual(1, results.Count);
            Assert.AreEqual(PathStatus.Success, results[0].Status);
        }

        [Test]
        public void ManyRequests_AllCompleteExactlyOnce() {
            var seen = new HashSet<int>();
            var rng = new System.Random(3);
            for (int i = 0; i < 200; i++) {
                manager.Request(new PathRequest(C(rng.Next(8), rng.Next(8)), C(rng.Next(8), rng.Next(8)), rng.Next(-2, 3)),
                    r => Assert.IsTrue(seen.Add(r.RequestId), "duplicate delivery"));
            }

            while (manager.PendingCount > 0) manager.Process(7);
            Assert.AreEqual(200, seen.Count);
        }
        #endregion
    }
}