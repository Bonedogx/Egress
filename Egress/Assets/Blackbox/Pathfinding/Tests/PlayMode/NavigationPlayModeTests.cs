using System;
using System.Collections;
using Blackbox.Pathfinding.Graphs;
using Blackbox.Pathfinding.Integration;
using Blackbox.Pathfinding.Movement;
using Blackbox.Pathfinding.Navigation;
using Blackbox.Pathfinding.Requests;
using Blackbox.Pathfinding.UnityIntegration.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Blackbox.Pathfinding.Tests.PlayMode {
    /// <summary>
    /// End-to-end checks of the full chain: scan -> request -> path -> follow -> arrive, with both movers.
    /// The world is built in code: a 24x24 ground plane (top at y = 0) and a 0.8-wide wall along x = 0 that
    /// spans z = -10..4, leaving a gap for z > 4. Agents on opposite sides must walk through the gap.
    /// </summary>
    /// <remarks>
    /// Layers: the built-in "Water" (4) and "TransparentFX" (1) layers are used for ground and obstacles
    /// because they exist in every project, so the tests need no layer setup. Nothing is registered with
    /// ServiceLocator.Global; every component is wired to the test system through its override.
    /// </remarks>
    public class NavigationPlayModeTests {
        private const int GroundLayer = 4;
        private const int ObstacleLayer = 1;

        // Cell centres on either side of the wall (the grid is 20x20 with 1 m cells centred on the origin).
        private static readonly Vector3 West = new Vector3(-3.5f, 0f, 0.5f);
        private static readonly Vector3 East = new Vector3(3.5f, 0f, 0.5f);

        private GameObject root;
        private PathfindingSystem system;
        private GridGraphComponent grid;
        private PhysicsMaterial slippery;

        #region Setup / teardown
        [UnitySetUp]
        public IEnumerator SetUp() {
            root = new GameObject("PathfindingTestWorld");

            MakeBox("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 24f), GroundLayer);
            MakeBox("Wall", new Vector3(0f, 1f, -3f), new Vector3(0.8f, 2f, 14f), ObstacleLayer);

            var systemGo = new GameObject("Pathfinding System");
            systemGo.transform.SetParent(root.transform);
            system = systemGo.AddComponent<PathfindingSystem>();
            system.RegisterWithServiceLocator = false; // before Start, so nothing leaks into ServiceLocator.Global

            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(root.transform);
            grid = gridGo.AddComponent<GridGraphComponent>();
            grid.Configure(20, 20, 1f);
            grid.ConfigureMasks(1 << GroundLayer, 1 << ObstacleLayer);
            grid.SetSystem(system);

            slippery = new PhysicsMaterial("TestSlippery") {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };

            // Let the new colliders enter the physics scene and let Start() run (it scans once on its own),
            // then scan explicitly so the graph is known-good before any agent exists.
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(grid.Scan(), "test grid failed to scan");
        }

        [UnityTearDown]
        public IEnumerator TearDown() {
            if (root) Object.Destroy(root);
            if (slippery) Object.Destroy(slippery);
            yield return null;
        }
        #endregion

        #region Scene sanity
        [Test]
        public void Scan_BlocksTheWallAndLeavesTheGap() {
            GridGraph graph = grid.Graph;

            Assert.IsTrue(grid.IsScanned);
            Assert.Greater(grid.LastReport.Obstructed, 0);

            AssertCell(graph, new Vector3(0.5f, 0f, 0.5f), false, "wall, east column");
            AssertCell(graph, new Vector3(-0.5f, 0f, 0.5f), false, "wall, west column");
            AssertCell(graph, new Vector3(0.5f, 0f, 5.5f), true, "the gap");
            AssertCell(graph, new Vector3(-5.5f, 0f, 0.5f), true, "open ground");
        }
        #endregion

        #region Following
        [UnityTest]
        public IEnumerator TransformMover_RoutesAroundTheWall_AndArrives() {
            NavigationAgent agent = SpawnTransformAgent(West);
            yield return DriveAroundWall(agent, East, 25f);
        }

        [UnityTest]
        public IEnumerator RigidbodyMover_RoutesAroundTheWall_AndArrives() {
            NavigationAgent agent = SpawnRigidbodyAgent(West);
            Rigidbody body = agent.GetComponent<Rigidbody>();

            float maxY = float.MinValue;
            yield return DriveAroundWall(agent, East, 40f, () => maxY = Mathf.Max(maxY, agent.transform.position.y));

            Assert.Less(maxY, 0.6f, "a gravity-driven body must stay on the ground, not lift off");
            Assert.Less(body.linearVelocity.magnitude, 0.5f, "the body should have stopped at the destination");
        }

        [UnityTest]
        public IEnumerator PauseAndResume_FreezesThenContinues() {
            NavigationAgent agent = SpawnTransformAgent(West);
            agent.SetDestination(East);
            yield return WaitFor(() => agent.transform.position.z > 1.5f, 15f, "the agent to start moving");

            agent.Pause();
            Assert.IsTrue(agent.IsPaused);
            yield return new WaitForSeconds(1f); // braking from 4 m/s at 8 m/s² takes 0.5 s

            Vector3 stopped = agent.transform.position;
            yield return new WaitForSeconds(0.5f);
            Assert.Less((agent.transform.position - stopped).magnitude, 0.01f, "a paused agent must not drift");

            agent.Resume();
            yield return WaitFor(() => agent.ReachedDestination, 25f, "arrival after resume");
            Assert.Less(PlanarDistance(agent.transform.position, East), 0.4f);
        }
        #endregion

        #region Changes while following
        [UnityTest]
        public IEnumerator Teleport_MidPath_RepathsFromTheNewPosition() {
            NavigationAgent agent = SpawnTransformAgent(West);
            int teleports = 0;
            agent.Teleported += _ => teleports++;

            agent.SetDestination(East);
            yield return WaitFor(() => agent.transform.position.z > 2.5f, 15f, "the agent to head for the gap");

            Vector3 teleportTarget = new Vector3(-6.5f, 0f, -6.5f);
            agent.Teleport(teleportTarget);

            Assert.AreEqual(1, teleports);
            Assert.AreEqual(NavigationState.WaitingForPath, agent.State, "the old path is no longer valid");
            yield return null;
            Assert.Less(PlanarDistance(agent.transform.position, teleportTarget), 0.3f, "no leftover velocity after a teleport");

            yield return WaitFor(() => agent.ReachedDestination, 30f, "arrival after the teleport");
            Assert.Less(PlanarDistance(agent.transform.position, East), 0.4f);
            Assert.Less(PlanarDistance(agent.CurrentPath.Waypoints[0], teleportTarget), 1.5f,
                "the final path must start where the agent was teleported to");
        }

        [UnityTest]
        public IEnumerator MovingTarget_TriggersARepath() {
            var target = new GameObject("Target").transform;
            target.SetParent(root.transform);
            target.position = East;

            NavigationAgent agent = SpawnTransformAgent(West);
            agent.SetTarget(target);

            yield return new WaitForSeconds(1.5f);
            Vector3 newTarget = new Vector3(3.5f, 0f, -6.5f);
            target.position = newTarget;

            yield return WaitFor(() => agent.ReachedDestination, 30f, "arrival at the moved target");
            Assert.Less(PlanarDistance(agent.transform.position, newTarget), 0.5f);
        }

        [UnityTest]
        public IEnumerator GraphRescan_TriggersARepath() {
            NavigationAgent agent = SpawnTransformAgent(West);
            agent.SetDestination(East);

            yield return WaitFor(() => agent.CurrentPath != null && agent.CurrentPath.IsSuccess, 5f, "the first path");
            PathResult first = agent.CurrentPath;

            Assert.IsTrue(grid.Scan());
            yield return WaitFor(() => !ReferenceEquals(agent.CurrentPath, first), 5f, "a new path after the rescan");
            Assert.IsTrue(agent.CurrentPath.IsSuccess);

            yield return WaitFor(() => agent.ReachedDestination, 30f, "arrival after the repath");
            Assert.Less(PlanarDistance(agent.transform.position, East), 0.4f);
        }
        #endregion

        #region Failure
        [UnityTest]
        public IEnumerator UnreachableDestination_FailsExplicitly_AndTheAgentStaysPut() {
            NavigationAgent agent = SpawnTransformAgent(West);
            Vector3 start = agent.transform.position;

            agent.SetDestination(new Vector3(100f, 0f, 100f)); // far outside the grid and beyond the snap radius
            yield return WaitFor(() => agent.State == NavigationState.Failed, 5f, "the request to fail");
            yield return new WaitForSeconds(0.3f);

            Assert.AreEqual(PathStatus.InvalidEnd, agent.FailureStatus);
            Assert.AreEqual(Vector3.zero, agent.DesiredVelocity);
            Assert.Less((agent.transform.position - start).magnitude, 0.01f, "a failed request must not move the agent");
        }
        #endregion

        #region Helpers
        private GameObject MakeBox(string name, Vector3 position, Vector3 scale, int layer) {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root.transform);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.layer = layer;
            return go;
        }

        /// <summary>Agent with a pivot at its feet (so Height Offset 0 is correct) and a TransformMover.</summary>
        private NavigationAgent SpawnTransformAgent(Vector3 position) {
            var go = new GameObject("TransformAgent");
            go.transform.SetParent(root.transform);
            go.transform.position = position;

            NavigationAgent agent = CreateAgent(go);
            go.AddComponent<TransformMover>();
            return agent;
        }

        /// <summary>
        /// Agent with a feet-level pivot, a frictionless capsule collider on a child (so the pivot stays at the
        /// ground and Height Offset 0 is correct), rotation frozen, and a RigidbodyMover.
        /// </summary>
        private NavigationAgent SpawnRigidbodyAgent(Vector3 position) {
            var go = new GameObject("RigidbodyAgent");
            go.transform.SetParent(root.transform);
            go.transform.position = position + Vector3.up * 0.1f; // starts just above the ground and settles

            Rigidbody body = go.AddComponent<Rigidbody>();
            body.constraints = RigidbodyConstraints.FreezeRotation;

            var colliderGo = new GameObject("Collider");
            colliderGo.transform.SetParent(go.transform, false);
            colliderGo.transform.localPosition = Vector3.up;
            var capsule = colliderGo.AddComponent<CapsuleCollider>();
            capsule.radius = 0.3f; // smaller than the scan's agent radius (0.4) so the body has clearance
            capsule.height = 2f;
            capsule.sharedMaterial = slippery;

            NavigationAgent agent = CreateAgent(go);
            go.AddComponent<RigidbodyMover>();
            return agent;
        }

        private NavigationAgent CreateAgent(GameObject go) {
            var agent = go.AddComponent<NavigationAgent>(); // adds its Seeker automatically
            go.GetComponent<Seeker>().SetSystem(system);
            return agent;
        }

        /// <summary>Sends the agent to <paramref name="destination"/> and checks it used the gap and arrived.</summary>
        private IEnumerator DriveAroundWall(NavigationAgent agent, Vector3 destination, float timeout, Action onFrame = null) {
            agent.SetDestination(destination);

            float maxZ = float.MinValue;
            bool enteredWall = false;
            yield return WaitFor(() => {
                Vector3 p = agent.transform.position;
                maxZ = Mathf.Max(maxZ, p.z);
                if (Mathf.Abs(p.x) < 0.3f && p.z < 3.9f) enteredWall = true;
                onFrame?.Invoke();
                return agent.ReachedDestination;
            }, timeout, "the agent to arrive");

            Assert.IsFalse(enteredWall, "the agent walked through the wall");
            Assert.Greater(maxZ, 4f, "the agent should have gone through the gap (z > 4)");
            Assert.AreEqual(NavigationState.Arrived, agent.State);
            Assert.AreEqual(PathStatus.Success, agent.FailureStatus);
            Assert.Less(PlanarDistance(agent.transform.position, destination), 0.4f);
        }

        private static void AssertCell(GridGraph graph, Vector3 world, bool walkable, string what) {
            Assert.IsTrue(graph.TryWorldToIndex(world, out int index), $"{what}: position is outside the grid");
            Assert.AreEqual(walkable, graph.IsWalkable(index), what);
        }

        private static float PlanarDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Polls every frame until the condition is true; fails the test (with a reason) on timeout.</summary>
        private static IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds, string description) {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition()) {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"Timed out after {timeoutSeconds}s waiting for: {description}");
                yield return null;
            }
        }
        #endregion
    }
}