using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Pathfinding.Algorithms;
using NUnit.Framework;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class BinaryHeapOpenSetTests {
        [Test]
        public void EmptyHeap_PopReturnsFalse() {
            var heap = new BinaryHeapOpenSet();
            Assert.IsFalse(heap.TryPop(out _));
            Assert.AreEqual(0, heap.Count);
        }

        [Test]
        public void PopsInAscendingF_ThenHThenNode() {
            var heap = new BinaryHeapOpenSet();
            heap.Push(new OpenEntry(5, 10, 10)); // F 20
            heap.Push(new OpenEntry(2, 5, 5));   // F 10
            heap.Push(new OpenEntry(9, 12, 8));  // F 20, lower H than node 5
            heap.Push(new OpenEntry(1, 10, 10)); // F 20, same H as node 5, lower node id

            var order = new List<int>();
            while (heap.TryPop(out OpenEntry e)) order.Add(e.Node);

            CollectionAssert.AreEqual(new[] { 2, 9, 1, 5 }, order);
        }

        [Test]
        public void RandomPushPop_MatchesSortedOrder_AndGrowsBeyondInitialCapacity() {
            var rng = new Random(5);
            var heap = new BinaryHeapOpenSet();
            var all = new List<OpenEntry>();

            for (int i = 0; i < 1000; i++) {
                var e = new OpenEntry(i, rng.Next(0, 500), rng.Next(0, 500));
                all.Add(e);
                heap.Push(e);
            }

            var expected = all.OrderBy(e => e.F).ThenBy(e => e.H).ThenBy(e => e.Node).Select(e => e.Node).ToList();
            var actual = new List<int>();
            while (heap.TryPop(out OpenEntry e)) actual.Add(e.Node);

            CollectionAssert.AreEqual(expected, actual);
        }

        [Test]
        public void InterleavedPushAndPop_StaysOrdered() {
            var rng = new Random(11);
            var heap = new BinaryHeapOpenSet();
            long lastPopped = long.MinValue;
            int live = 0;

            for (int i = 0; i < 500; i++) {
                // Only push values >= the last popped F so the sequence of pops must be non-decreasing.
                heap.Push(new OpenEntry(i, lastPopped == long.MinValue ? 0 : lastPopped + rng.Next(0, 50), 0));
                live++;
                if (rng.Next(3) == 0 && heap.TryPop(out OpenEntry e)) {
                    Assert.GreaterOrEqual(e.F, lastPopped);
                    lastPopped = e.F;
                    live--;
                }
            }

            Assert.AreEqual(live, heap.Count);
        }

        [Test]
        public void Clear_EmptiesHeap_AndItCanBeReused() {
            var heap = new BinaryHeapOpenSet();
            heap.Push(new OpenEntry(1, 1, 1));
            heap.Clear();

            Assert.AreEqual(0, heap.Count);
            heap.Push(new OpenEntry(2, 3, 0));
            Assert.IsTrue(heap.TryPop(out OpenEntry e));
            Assert.AreEqual(2, e.Node);
        }
    }
}