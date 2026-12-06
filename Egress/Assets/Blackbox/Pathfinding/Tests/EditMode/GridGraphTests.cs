using System;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using NUnit.Framework;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class GridGraphTests {
        private static GridGraph Make(int width, int depth) => new GridGraph(new GridSettings(width, depth, 1f));

        [Test]
        public void DefaultSettings_AreRejected() =>
            Assert.Throws<ArgumentException>(() => new GridGraph(default));

        [Test]
        public void NewGraph_IsFullyWalkable_WithZeroedNodeData() {
            GridGraph graph = Make(4, 3);

            Assert.AreEqual(12, graph.NodeCount);
            for (int i = 0; i < graph.NodeCount; i++) {
                GraphNode n = graph.GetNode(i);
                Assert.IsTrue(n.Walkable);
                Assert.AreEqual(0, n.Penalty);
                Assert.AreEqual(0, n.Tag);
                Assert.AreEqual(0f, n.Height);
            }
        }

        [Test]
        public void Indexing_IsRowMajor() {
            GridGraph graph = Make(4, 3);

            Assert.AreEqual(0, graph.ToIndex(new GridCoord(0, 0)));
            Assert.AreEqual(3, graph.ToIndex(new GridCoord(3, 0)));
            Assert.AreEqual(4, graph.ToIndex(new GridCoord(0, 1)));
            Assert.AreEqual(6, graph.ToIndex(new GridCoord(2, 1)));
            Assert.AreEqual(11, graph.ToIndex(new GridCoord(3, 2)));
        }

        [Test]
        public void IndexAndCoord_RoundTrip_ForEveryNode() {
            GridGraph graph = Make(5, 7);

            for (int i = 0; i < graph.NodeCount; i++) {
                GridCoord c = graph.IndexToCoord(i);
                Assert.IsTrue(graph.InBounds(c));
                Assert.AreEqual(i, graph.ToIndex(c));
            }
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(4, 0)]
        [TestCase(0, 3)]
        [TestCase(4, 3)]
        public void OutOfBoundsCoord_IsRejected_Safely(int x, int z) {
            GridGraph graph = Make(4, 3);
            var c = new GridCoord(x, z);

            Assert.IsFalse(graph.InBounds(c));
            Assert.IsFalse(graph.TryGetIndex(c, out int index));
            Assert.AreEqual(-1, index);
            Assert.Throws<ArgumentOutOfRangeException>(() => graph.ToIndex(c));
        }

        [TestCase(-1)]
        [TestCase(12)]
        public void InvalidIndex_Throws(int index) {
            GridGraph graph = Make(4, 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => graph.IndexToCoord(index));
            Assert.Throws<ArgumentOutOfRangeException>(() => graph.GetNode(index));
            Assert.Throws<ArgumentOutOfRangeException>(() => graph.SetNode(index, new GraphNode()));
            Assert.Throws<ArgumentOutOfRangeException>(() => graph.SetWalkable(index, false));
        }

        [Test]
        public void SetNode_ChangesOnlyTargetNode() {
            GridGraph graph = Make(3, 3);
            graph.SetNode(4, new GraphNode { Walkable = true, Penalty = 7, Tag = 2, Height = 1.5f });

            GraphNode changed = graph.GetNode(4);
            Assert.AreEqual(7, changed.Penalty);
            Assert.AreEqual(2, changed.Tag);
            Assert.AreEqual(1.5f, changed.Height);
            Assert.AreEqual(0, graph.GetNode(3).Penalty);
            Assert.AreEqual(0, graph.GetNode(5).Penalty);
        }

        [Test]
        public void SetNode_NegativePenalty_Throws() {
            GridGraph graph = Make(3, 3);
            Assert.Throws<ArgumentOutOfRangeException>(
                () => graph.SetNode(0, new GraphNode { Walkable = true, Penalty = -1 }));
        }

        [Test]
        public void SetWalkable_TogglesWithoutTouchingOtherData() {
            GridGraph graph = Make(3, 3);
            graph.SetNode(2, new GraphNode { Walkable = true, Penalty = 5 });

            graph.SetWalkable(2, false);

            Assert.IsFalse(graph.GetNode(2).Walkable);
            Assert.AreEqual(5, graph.GetNode(2).Penalty);
        }

        [Test]
        public void GetNode_ReturnsCopy_NotReference() {
            GridGraph graph = Make(2, 2);
            GraphNode copy = graph.GetNode(0);
            copy.Walkable = false;

            Assert.IsTrue(graph.GetNode(0).Walkable);
        }
    }
}