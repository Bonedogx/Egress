using System;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Requests;
using NUnit.Framework;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class PathfindingFilterAndResultTests {
        [Test]
        public void NewFilter_AllowsEveryTag_WithZeroPenalty() {
            var filter = new PathfindingFilter();
            for (int tag = 0; tag < 256; tag++) {
                Assert.IsTrue(filter.IsAllowed((byte)tag));
                Assert.AreEqual(0, filter.GetPenalty((byte)tag));
            }
        }

        [Test]
        public void Filter_SetsAreIndependentPerTag_AndChain() {
            var filter = new PathfindingFilter().SetAllowed(3, false).SetPenalty(4, 2500);

            Assert.IsFalse(filter.IsAllowed(3));
            Assert.IsTrue(filter.IsAllowed(4));
            Assert.AreEqual(2500, filter.GetPenalty(4));
            Assert.AreEqual(0, filter.GetPenalty(3));

            filter.SetAllowed(3, true);
            Assert.IsTrue(filter.IsAllowed(3));
        }

        [Test]
        public void Filter_AcceptsHighestTag_AndRejectsNegativePenalty() {
            var filter = new PathfindingFilter().SetAllowed(255, false);
            Assert.IsFalse(filter.IsAllowed(255));
            Assert.Throws<ArgumentOutOfRangeException>(() => filter.SetPenalty(0, -1));
        }

        [Test]
        public void ResultFactories_EnforceTheirContracts() {
            PathResult ok = PathResult.Success(new[] { 1, 2 }, 10, 3);
            Assert.IsTrue(ok.IsSuccess);
            Assert.AreEqual(3, ok.NodesExpanded);

            PathResult bad = PathResult.Failure(PathStatus.NoPath, "nope", 4);
            Assert.IsFalse(bad.IsSuccess);
            Assert.AreEqual(0, bad.NodeIds.Count);
            Assert.AreEqual("nope", bad.FailureDetail);

            Assert.Throws<ArgumentException>(() => PathResult.Success(Array.Empty<int>(), 0, 0));
            Assert.Throws<ArgumentException>(() => PathResult.Success(null, 0, 0));
            Assert.Throws<ArgumentException>(() => PathResult.Failure(PathStatus.Success, "x"));
        }
    }
}