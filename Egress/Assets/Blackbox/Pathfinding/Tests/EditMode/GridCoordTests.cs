using System.Collections.Generic;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using NUnit.Framework;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class GridCoordTests {
        [Test]
        public void EqualCoords_AreEqual_AndShareHash() {
            var a = new GridCoord(3, 7);
            var b = new GridCoord(3, 7);

            Assert.IsTrue(a == b);
            Assert.IsFalse(a != b);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void DifferentCoords_AreNotEqual() {
            Assert.IsTrue(new GridCoord(1, 2) != new GridCoord(2, 1));
            Assert.IsFalse(new GridCoord(1, 2).Equals("not a coord"));
        }

        [Test]
        public void Coord_WorksAsHashSetKey() {
            var set = new HashSet<GridCoord> { new GridCoord(1, 1), new GridCoord(1, 1), new GridCoord(2, 1) };
            Assert.AreEqual(2, set.Count);
        }

        [Test]
        public void ToString_ShowsXThenZ() => Assert.AreEqual("(4, 9)", new GridCoord(4, 9).ToString());
    }
}