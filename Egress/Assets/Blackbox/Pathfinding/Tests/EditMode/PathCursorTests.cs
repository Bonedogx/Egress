using System;
using Blackbox.Pathfinding.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Blackbox.Pathfinding.Tests.EditMode {
    public class PathCursorTests {
        private static Vector3[] Line(int count) {
            var points = new Vector3[count];
            for (int i = 0; i < count; i++) points[i] = new Vector3(i, 0f, 0f);
            return points;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual) =>
            Assert.LessOrEqual((expected - actual).magnitude, 1e-5f, $"Expected {expected} but was {actual}");

        [Test]
        public void NewCursor_HasNoPath() {
            var cursor = new PathCursor();

            Assert.IsFalse(cursor.HasPath);
            Assert.IsFalse(cursor.HasArrived);
            Assert.IsFalse(cursor.TryGetTarget(out _));
            Assert.IsFalse(cursor.Advance(Vector3.zero, 1f));
            Assert.AreEqual(Vector3.zero, cursor.DesiredDirection(Vector3.zero));
            Assert.AreEqual(0f, cursor.RemainingDistance(Vector3.zero));
        }

        [Test]
        public void Reset_WithNullOrEmpty_ClearsTheCursor() {
            var cursor = new PathCursor();
            cursor.Reset(Line(3), Vector3.zero);
            Assert.IsTrue(cursor.HasPath);

            cursor.Reset(null, Vector3.zero);
            Assert.IsFalse(cursor.HasPath);

            cursor.Reset(Line(3), Vector3.zero);
            cursor.Reset(Array.Empty<Vector3>(), Vector3.zero);
            Assert.IsFalse(cursor.HasPath);
        }

        [Test]
        public void Reset_AtStart_BeginsAtFirstWaypoint() {
            var cursor = new PathCursor();
            cursor.Reset(Line(4), new Vector3(0f, 0f, 0f));

            Assert.AreEqual(0, cursor.CurrentIndex);
            Assert.AreEqual(4, cursor.WaypointCount);
        }

        [Test]
        public void Reset_WhenAlreadyPastTheFirstWaypoint_SkipsIt() {
            var cursor = new PathCursor();
            cursor.Reset(Line(4), new Vector3(0.8f, 0f, 0f));

            Assert.AreEqual(1, cursor.CurrentIndex,
                "agent is closer to waypoint 1 than waypoint 0 is, so don't walk back");
        }

        [Test]
        public void Reset_BehindTheFirstWaypoint_DoesNotSkip() {
            var cursor = new PathCursor();
            cursor.Reset(Line(4), new Vector3(-2f, 0f, 0f));
            Assert.AreEqual(0, cursor.CurrentIndex);
        }

        [Test]
        public void Advance_ConsumesWaypointsWithinTolerance_AndStopsAtTheFirstOutOfRange() {
            var cursor = new PathCursor();
            cursor.Reset(Line(5), Vector3.zero);

            Assert.IsFalse(cursor.Advance(new Vector3(-1f, 0f, 0f), 0.1f), "too far from waypoint 0");
            Assert.IsTrue(cursor.Advance(new Vector3(0.05f, 0f, 0f), 0.1f));
            Assert.AreEqual(1, cursor.CurrentIndex);

            // A big tolerance can swallow several waypoints in one call.
            Assert.IsTrue(cursor.Advance(new Vector3(2f, 0f, 0f), 1.1f));
            Assert.AreEqual(4, cursor.CurrentIndex);
        }

        [Test]
        public void ReachingTheLastWaypoint_MeansArrived() {
            var cursor = new PathCursor();
            cursor.Reset(Line(3), Vector3.zero);

            cursor.Advance(new Vector3(0f, 0f, 0f), 0.1f);
            cursor.Advance(new Vector3(1f, 0f, 0f), 0.1f);
            Assert.IsFalse(cursor.HasArrived);

            cursor.Advance(new Vector3(2f, 0f, 0f), 0.1f);
            Assert.IsTrue(cursor.HasArrived);
            Assert.IsTrue(cursor.HasPath);
            Assert.IsFalse(cursor.TryGetTarget(out _));
            Assert.AreEqual(0f, cursor.RemainingDistance(new Vector3(2f, 0f, 0f)));
            Assert.AreEqual(Vector3.zero, cursor.DesiredDirection(Vector3.zero));
        }

        [Test]
        public void SingleWaypointPath_IsReachedByApproachingIt() {
            var cursor = new PathCursor();
            cursor.Reset(new[] { new Vector3(5f, 0f, 0f) }, Vector3.zero);

            Assert.IsFalse(cursor.Advance(Vector3.zero, 0.2f));
            Assert.IsTrue(cursor.Advance(new Vector3(4.9f, 0f, 0f), 0.2f));
            Assert.IsTrue(cursor.HasArrived);
        }

        [Test]
        public void TryGetTarget_ReturnsTheCurrentWaypoint() {
            var cursor = new PathCursor();
            cursor.Reset(Line(4), Vector3.zero);
            cursor.Advance(Vector3.zero, 0.1f);

            Assert.IsTrue(cursor.TryGetTarget(out Vector3 target));
            AssertNear(new Vector3(1f, 0f, 0f), target);
        }

        [Test]
        public void DesiredDirection_IsUnitLengthTowardsTheTarget() {
            var cursor = new PathCursor();
            cursor.Reset(new[] { new Vector3(3f, 4f, 0f) }, Vector3.zero);

            Vector3 direction = cursor.DesiredDirection(Vector3.zero);
            AssertNear(new Vector3(0.6f, 0.8f, 0f), direction);
            Assert.AreEqual(1f, direction.magnitude, 1e-5f);
        }

        [Test]
        public void RemainingDistance_SumsTheRestOfThePath() {
            var cursor = new PathCursor();
            cursor.Reset(Line(5), new Vector3(-1f, 0f, 0f)); // path x = 0..4, agent at x = -1, index 0

            Assert.AreEqual(5f, cursor.RemainingDistance(new Vector3(-1f, 0f, 0f)), 1e-5f);

            cursor.Advance(Vector3.zero, 0.01f);
            Assert.AreEqual(3.5f, cursor.RemainingDistance(new Vector3(0.5f, 0f, 0f)), 1e-5f);
        }

        [Test]
        public void Advance_RejectsBadTolerance() {
            var cursor = new PathCursor();
            Assert.Throws<ArgumentOutOfRangeException>(() => cursor.Advance(Vector3.zero, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => cursor.Advance(Vector3.zero, float.NaN));
        }

        [Test]
        public void Clear_RemovesThePath() {
            var cursor = new PathCursor();
            cursor.Reset(Line(3), Vector3.zero);
            cursor.Clear();

            Assert.IsFalse(cursor.HasPath);
            Assert.AreEqual(0, cursor.CurrentIndex);
        }
    }
}