using System;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Blackbox.Pathfinding.Integration {
    /// <summary>
    /// Scene component that defines a grid, scans the physics world into a <see cref="GridGraph"/>, and
    /// hands the graph to the <see cref="PathfindingSystem"/>.
    /// </summary>
    /// <remarks>
    /// Placement: the GameObject's position and rotation place the grid. With <c>Center On Transform</c> the
    /// grid is centred on the transform; otherwise the transform is the grid's minimum-X/minimum-Z corner.
    /// Scale is ignored. A tilted GameObject gives a tilted grid (rays follow the grid's own up axis).
    /// Scanning in Play Mode also binds the graph to the system (the assigned override, else the one
    /// registered in ServiceLocator.Global). Scanning in Edit Mode only builds the graph.
    /// </remarks>
    public class GridGraphComponent : MonoBehaviour {
        #region Inspector
        [Title("Grid")]
        [SerializeField, Min(1)] private int width = 20;
        [SerializeField, Min(1)] private int depth = 20;
        [SerializeField, Min(0.01f)] private float nodeSize = 1f;
        [SerializeField] private bool centerOnTransform = true;
        [SerializeField] private GridConnectivity connectivity = GridConnectivity.EightWay;
        [SerializeField] private bool allowCornerCutting;
        [SerializeField] private bool limitStepHeight = true;
        [SerializeField, Min(0f)] private float maxStepHeight = 0.5f;

        [Title("Scan")]
        [SerializeField] private bool scanOnStart = true;
        [SerializeField] private bool useGroundRaycast = true;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField, Min(0.1f)] private float rayStartHeight = 20f;
        [SerializeField, Min(0.1f)] private float rayLength = 40f;
        [SerializeField, Range(1f, 90f)] private float maxSlopeDegrees = 45f;
        [SerializeField, Min(0.01f)] private float agentRadius = 0.4f;
        [SerializeField, Min(0.01f)] private float agentHeight = 1.8f;
        [SerializeField, Min(0f)] private float stepClearance = 0.3f;

        [Title("Binding")]
        [Tooltip("Optional. When empty, the system registered in ServiceLocator.Global is used.")]
        [SerializeField] private PathfindingSystem systemOverride;

        [SerializeField] private bool logScanResults = true;

        [Title("Debug")]
        [Tooltip("Draw the grid in the Scene view: scanned cells (blocked / walkable) and optionally their connections. Before the first scan only the footprint is drawn.")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private bool drawOnlyWhenSelected;
        [SerializeField] private bool drawBlockedCells = true;
        [SerializeField] private bool drawWalkableCells = true;
        [Tooltip("Draw a line for every connection between neighbouring cells.")]
        [SerializeField] private bool drawConnections;
        [Tooltip("Graphs with more nodes than this draw only their footprint, so a huge grid cannot freeze the editor.")]
        [SerializeField, Min(1)] private int maxGizmoNodes = 10000;
        [SerializeField] private Color walkableColor = new Color(0.2f, 0.9f, 0.4f, 0.25f);
        [SerializeField] private Color blockedColor = new Color(1f, 0.2f, 0.2f, 0.45f);
        [Tooltip("Cells that scanned as walkable but are covered by a runtime blocker.")]
        [SerializeField] private Color blockerColor = new Color(1f, 0.6f, 0.1f, 0.45f);
        [SerializeField] private Color connectionColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color footprintColor = new Color(1f, 0.9f, 0.2f, 1f);
        #endregion

        #region Public State
        /// <summary>The most recently scanned graph, or null before the first scan.</summary>
        public GridGraph Graph { get; private set; }

        public bool IsScanned => Graph != null;

        /// <summary>Counts from the last successful scan.</summary>
        public GridScanReport LastReport { get; private set; }

        /// <summary>Raised after every successful scan, with the new graph.</summary>
        public event Action<GridGraph> Scanned;
        #endregion

        #region Unity Lifecycle
        private void Start() {
            if (scanOnStart) Scan();
        }

        private void OnValidate() {
            width = Mathf.Max(1, width);
            depth = Mathf.Max(1, depth);
            nodeSize = Mathf.Max(0.01f, nodeSize);
            rayLength = Mathf.Max(0.1f, rayLength);
            rayStartHeight = Mathf.Max(0.1f, rayStartHeight);
        }
        #endregion

        #region Public API
        /// <summary>Overrides which system receives the graph. Pass null to use ServiceLocator.</summary>
        public void SetSystem(PathfindingSystem system) => systemOverride = system;

        /// <summary>Sets grid dimensions from code. Takes effect on the next scan.</summary>
        public void Configure(int newWidth, int newDepth, float newNodeSize) {
            width = newWidth;
            depth = newDepth;
            nodeSize = newNodeSize;
        }

        /// <summary>Sets the physics layers from code. Takes effect on the next scan.</summary>
        public void ConfigureMasks(LayerMask ground, LayerMask obstacles) {
            groundMask = ground;
            obstacleMask = obstacles;
        }

        /// <summary>
        /// Builds a new graph and scans the physics world into it. Returns false (and logs why) if the
        /// settings are invalid; the previous graph is kept in that case.
        /// </summary>
        [Button("Scan Graph")]
        public bool Scan() {
            GridGraph graph;
            GridScanReport report;

            try {
                graph = new GridGraph(BuildGridSettings());
                report = GridScanner.Scan(graph, BuildScanSettings());
            } catch (ArgumentException e) {
                CustomLogger.LogError(true, $"Scan failed for '{name}': {e.Message}");
                return false;
            }

            Graph = graph;
            LastReport = report;
            CustomLogger.Log(logScanResults, $"'{name}' scanned {width}x{depth} grid: {report}");

            if (Application.isPlaying) BindToSystem();
            Scanned?.Invoke(graph);
            return true;
        }
        #endregion

        #region Gizmos
        // Each undirected edge once: the other four directions are their opposites.
        private static readonly int[] EdgeDirections = { 0, 1, 4, 5 };

        private void OnDrawGizmos() {
            if (drawGizmos && !drawOnlyWhenSelected) DrawGraphGizmos();
        }

        private void OnDrawGizmosSelected() {
            if (drawGizmos && drawOnlyWhenSelected) DrawGraphGizmos();
        }

        private void DrawGraphGizmos() {
            GridGraph graph = Graph;
            GridSettings settings;
            if (graph != null) {
                settings = graph.Settings;
            } else {
                try {
                    settings = BuildGridSettings();
                } catch (ArgumentException) {
                    return; // invalid inspector values: nothing sensible to draw
                }
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;

            // Drawing in the grid's own frame makes tilted and rotated grids work without per-cell rotation maths.
            Gizmos.matrix = Matrix4x4.TRS(settings.Origin, settings.Rotation, Vector3.one);

            DrawFootprint(settings);
            if (graph != null && graph.NodeCount <= maxGizmoNodes) DrawCells(graph);

            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        private void DrawFootprint(GridSettings settings) {
            float extentX = settings.Width * settings.NodeSize;
            float extentZ = settings.Depth * settings.NodeSize;
            Vector3 a = Vector3.zero;
            Vector3 b = new Vector3(extentX, 0f, 0f);
            Vector3 c = new Vector3(extentX, 0f, extentZ);
            Vector3 d = new Vector3(0f, 0f, extentZ);

            Gizmos.color = footprintColor;
            Gizmos.DrawLine(a, b);
            Gizmos.DrawLine(b, c);
            Gizmos.DrawLine(c, d);
            Gizmos.DrawLine(d, a);
        }

        private void DrawCells(GridGraph graph) {
            float size = graph.Settings.NodeSize;
            Vector3 cellSize = new Vector3(size * 0.9f, 0.02f, size * 0.9f);

            for (int i = 0; i < graph.NodeCount; i++) {
                GraphNode node = graph.GetNode(i);
                Vector3 center = LocalCellCenter(graph, i, node.Height);

                if (!node.IsTraversable) {
                    if (drawBlockedCells) {
                        Gizmos.color = node.Walkable ? blockerColor : blockedColor;
                        Gizmos.DrawCube(center, cellSize);
                    }
                    continue;
                }

                if (drawWalkableCells) {
                    Gizmos.color = walkableColor;
                    Gizmos.DrawCube(center, cellSize);
                }

                if (drawConnections) DrawNodeConnections(graph, i, center);
            }
        }

        private void DrawNodeConnections(GridGraph graph, int index, Vector3 center) {
            Gizmos.color = connectionColor;
            foreach (int direction in EdgeDirections) {
                if (!graph.TryGetNeighbor(index, direction, out int neighbor)) continue;
                Gizmos.DrawLine(center, LocalCellCenter(graph, neighbor, graph.GetNode(neighbor).Height));
            }
        }

        // Cell centre in the grid's local frame (the Gizmos matrix supplies origin and rotation).
        private static Vector3 LocalCellCenter(GridGraph graph, int index, float height) {
            GridCoord coord = graph.IndexToCoord(index);
            float size = graph.Settings.NodeSize;
            return new Vector3((coord.X + 0.5f) * size, height + 0.02f, (coord.Z + 0.5f) * size);
        }
        #endregion

        #region Private API
        private GridSettings BuildGridSettings() {
            Quaternion rotation = transform.rotation;
            Vector3 origin = transform.position;
            if (centerOnTransform) origin -= rotation * new Vector3(width * nodeSize * 0.5f, 0f, depth * nodeSize * 0.5f);

            return new GridSettings(width, depth, nodeSize, origin, rotation, connectivity, allowCornerCutting,
                limitStepHeight ? maxStepHeight : float.PositiveInfinity);
        }

        private GridScanSettings BuildScanSettings() => new GridScanSettings {
            UseGroundRaycast = useGroundRaycast,
            GroundMask = groundMask,
            ObstacleMask = obstacleMask,
            RayStartHeight = rayStartHeight,
            RayLength = rayLength,
            MaxSlopeDegrees = maxSlopeDegrees,
            AgentRadius = agentRadius,
            AgentHeight = agentHeight,
            StepHeight = stepClearance
        };

        private void BindToSystem() {
            PathfindingSystem target = systemOverride;
            if (!target && !ServiceLocator.Global.TryGet(out target)) {
                CustomLogger.LogWarning(true,
                    $"'{name}' scanned, but no PathfindingSystem was found. Assign one, or register it with the ServiceLocator before this scans.");
                return;
            }

            target.SetGraph(Graph);
        }
        #endregion
    }
}