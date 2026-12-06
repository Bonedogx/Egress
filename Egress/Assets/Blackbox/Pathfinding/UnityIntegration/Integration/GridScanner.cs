using System;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Core.Core;
using Blackbox.Pathfinding.Graphs;
using UnityEngine;

namespace Blackbox.Pathfinding.Integration {
    /// <summary>
    /// Fills a <see cref="GridGraph"/> from the physics scene: walkability and node height.
    /// This is the only place the grid touches <c>UnityEngine.Physics</c>.
    /// </summary>
    /// <remarks>
    /// Per cell, in the grid's own frame (so tilted grids work): cast a ray down along the grid's -up
    /// axis to find ground (no hit means unwalkable); reject ground steeper than the slope limit;
    /// then test an agent-sized capsule standing on the ground against the obstacle layers. Node
    /// <see cref="GraphNode.Height"/> is set from the ground hit; penalty and tag are preserved.
    /// Connections are rebuilt at the end. Trigger colliders are ignored. This is a synchronous
    /// O(cells) scan: expect a hitch on very large grids.
    /// </remarks>
    public static class GridScanner {
        /// <exception cref="ArgumentNullException">Graph or settings is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Settings are invalid.</exception>
        public static GridScanReport Scan(GridGraph graph, GridScanSettings settings) {
            if (graph == null) throw new ArgumentNullException(nameof(graph));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            settings.Validate();

            Vector3 up = graph.Settings.Rotation * Vector3.up;
            float radius = settings.AgentRadius;
            float bottomOffset = settings.StepHeight + radius;
            float topOffset = Mathf.Max(bottomOffset, settings.AgentHeight - radius);
            bool checkObstacles = settings.ObstacleMask.value != 0;

            var report = new GridScanReport { Total = graph.NodeCount };

            for (int i = 0; i < graph.NodeCount; i++) {
                Vector3 center = graph.CellCenterToWorld(graph.IndexToCoord(i), 0f);
                GraphNode node = graph.GetNode(i);
                node.Walkable = true;
                node.Height = 0f;
                Vector3 ground = center;

                if (settings.UseGroundRaycast) {
                    Vector3 origin = center + up * settings.RayStartHeight;
                    if (!Physics.Raycast(origin, -up, out RaycastHit hit, settings.RayLength,
                            settings.GroundMask, QueryTriggerInteraction.Ignore)) {
                        node.Walkable = false;
                        report.NoGround++;
                        graph.SetNode(i, node);
                        continue;
                    }

                    ground = hit.point;
                    node.Height = settings.RayStartHeight - hit.distance;

                    if (Vector3.Angle(up, hit.normal) > settings.MaxSlopeDegrees) {
                        node.Walkable = false;
                        report.TooSteep++;
                        graph.SetNode(i, node);
                        continue;
                    }
                }

                if (checkObstacles && Physics.CheckCapsule(ground + up * bottomOffset, ground + up * topOffset, radius,
                        settings.ObstacleMask, QueryTriggerInteraction.Ignore)) {
                    node.Walkable = false;
                    report.Obstructed++;
                } else {
                    report.Walkable++;
                }

                graph.SetNode(i, node);
            }

            graph.RecalculateConnections();
            return report;
        }
    }
}