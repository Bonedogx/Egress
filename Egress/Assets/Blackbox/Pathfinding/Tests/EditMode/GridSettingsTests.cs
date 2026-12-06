using System;
using Blackbox.Pathfinding.Graphs;
using NUnit.Framework;
using UnityEngine;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class GridSettingsTests {
        [Test]
        public void ValidSettings_ExposeValues_WithSensibleDefaults() {
            var s = new GridSettings(8, 5, 0.5f);

            Assert.AreEqual(8, s.Width);
            Assert.AreEqual(5, s.Depth);
            Assert.AreEqual(40, s.NodeCount);
            Assert.AreEqual(0.5f, s.NodeSize);
            Assert.AreEqual(Vector3.zero, s.Origin);
            Assert.AreEqual(GridConnectivity.EightWay, s.Connectivity);
            Assert.IsFalse(s.AllowCornerCutting);
            Assert.AreEqual(1f, Mathf.Abs(s.Rotation.w), 1e-5f);
        }

        [TestCase(0, 5)]
        [TestCase(5, 0)]
        [TestCase(-1, 5)]
        [TestCase(5, -1)]
        public void NonPositiveDimensions_Throw(int width, int depth) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new GridSettings(width, depth, 1f));

        [Test]
        public void NodeCountOverflow_Throws() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new GridSettings(65536, 65536, 1f));

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidNodeSize_Throws(float size) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new GridSettings(4, 4, size));

        [Test]
        public void NonFiniteOrigin_Throws() =>
            Assert.Throws<ArgumentException>(() => new GridSettings(4, 4, 1f, new Vector3(float.NaN, 0f, 0f)));

        [Test]
        public void ZeroQuaternion_Throws() =>
            Assert.Throws<ArgumentException>(() => new GridSettings(4, 4, 1f, rotation: new Quaternion(0f, 0f, 0f, 0f)));

        [Test]
        public void UnnormalisedRotation_IsNormalised() {
            var s = new GridSettings(4, 4, 1f, rotation: new Quaternion(0f, 0f, 0f, 2f));
            Assert.AreEqual(1f, s.Rotation.w, 1e-5f);
        }
    }
}