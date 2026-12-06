using System.Collections.Generic;
using Blackbox.Pathfinding.Integration;
using Blackbox.Pathfinding.Navigation;
using Blackbox.Pathfinding.Samples;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackbox.Pathfinding.Editor {
    /// <summary>
    /// Menu command that builds a ready-to-run demo in the open scene: ground, two staggered walls, a
    /// PathfindingSystem, a scanned grid, a capsule agent and a target sphere you can drag around.
    /// </summary>
    public static class DemoSceneBuilder {
        private const string MenuPath = "Tools/Blackbox/Pathfinding/Create Demo Setup";

        [MenuItem(MenuPath)]
        public static void Create() {
            if (!TryFindFreeLayers(out int groundLayer, out int obstacleLayer)) {
                EditorUtility.DisplayDialog("Pathfinding Demo",
                    "Needs two unused layers (index 8 or higher) for ground and obstacles. Name fewer layers or free two up and try again.", "OK");
                return;
            }

            var root = new GameObject("Pathfinding Demo");
            Undo.RegisterCreatedObjectUndo(root, "Create Pathfinding Demo");

            MakeBox(root, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 24f), groundLayer);
            MakeBox(root, "Wall A", new Vector3(-3f, 1f, 2f), new Vector3(0.8f, 2f, 16f), obstacleLayer);
            MakeBox(root, "Wall B", new Vector3(3f, 1f, -2f), new Vector3(0.8f, 2f, 16f), obstacleLayer);

            var systemGo = new GameObject("Pathfinding System");
            systemGo.transform.SetParent(root.transform);
            var system = systemGo.AddComponent<PathfindingSystem>();

            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(root.transform);
            var grid = gridGo.AddComponent<GridGraphComponent>();
            grid.Configure(24, 24, 1f);
            grid.ConfigureMasks(1 << groundLayer, 1 << obstacleLayer);
            grid.SetSystem(system);

            GameObject targetGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            targetGo.name = "Target (move me)";
            targetGo.transform.SetParent(root.transform);
            targetGo.transform.position = new Vector3(9f, 0.5f, 9f);

            GameObject agentGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            agentGo.name = "Agent";
            agentGo.transform.SetParent(root.transform);
            agentGo.transform.position = new Vector3(-9f, 1f, -9f);
            var follower = agentGo.AddComponent<SimplePathFollower>(); // adds its Seeker automatically
            agentGo.GetComponent<Seeker>().SetSystem(system);
            follower.SetTarget(targetGo.transform);

            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log($"Pathfinding demo created (ground layer {groundLayer}, obstacle layer {obstacleLayer}). Press Play, then drag the target in the Scene view.");
        }

        private static GameObject MakeBox(GameObject parent, string name, Vector3 position, Vector3 scale, int layer) {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.layer = layer;
            return go;
        }

        // Picks the first two layers from index 8 up that have no name, so the demo never reuses a layer the project already uses.
        private static bool TryFindFreeLayers(out int groundLayer, out int obstacleLayer) {
            var free = new List<int>();
            for (int i = 8; i < 32 && free.Count < 2; i++) {
                if (string.IsNullOrEmpty(LayerMask.LayerToName(i))) free.Add(i);
            }

            groundLayer = free.Count > 0 ? free[0] : -1;
            obstacleLayer = free.Count > 1 ? free[1] : -1;
            return free.Count == 2;
        }
    }
}