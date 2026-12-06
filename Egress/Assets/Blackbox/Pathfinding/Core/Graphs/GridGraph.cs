using System;
using System.Collections.Generic;
using Blackbox.Pathfinding.Core.Core;
using UnityEngine;

namespace Blackbox.Pathfinding.Graphs {
    /// <summary>
    /// Flat-array grid of <see cref="GraphNode"/>s with coordinate, index and world-position
    /// conversion. Contains no scene access: a scanner (Unity layer) fills in node data.
    /// </summary>
    /// <remarks>
    /// Indexing is row-major: <c>index = z * Width + x</c>.
    /// World -> cell mapping projects onto the grid plane (the world point's height is
    /// ignored) and uses floor semantics, so a point exactly on a cell boundary belongs to
    /// the cell with the higher coordinate. A newly created graph is fully walkable.
    ///
    /// Connections: each node's <see cref="GraphNode.ConnectionMask"/> is derived data, built by
    /// <see cref="RecalculateConnections"/> (run automatically on construction). Editing nodes
    /// with <see cref="SetNode"/> / <see cref="SetWalkable"/> does NOT update masks - call
    /// <see cref="RecalculateConnections"/> afterwards. Rules:
    /// a connection needs both end nodes walkable and in bounds. A diagonal additionally needs
    /// its two orthogonal cells: both walkable when corner cutting is disallowed (default), or
    /// at least one walkable when <see cref="GridSettings.AllowCornerCutting"/> is set.
    /// Connections are always symmetric. Four-way grids never set diagonal bits.
    ///
    /// Step height: when <see cref="GridSettings.MaxStepHeight"/> is finite, two nodes are only connected if
    /// their stored heights differ by at most that much. Only the two end nodes are compared (a diagonal does
    /// not look at the cells beside it), and the limit applies to orthogonal and diagonal steps alike.
    ///
    /// Partial updates: after editing a few nodes, <see cref="RecalculateConnections(GridCoord, GridCoord)"/>
    /// rebuilds only the edited rectangle plus a one-cell border, which is exactly the set of masks that can
    /// have changed (a mask depends only on the node and the cells within one step of it).
    ///
    /// Runtime updates: <see cref="Apply"/> adds and removes reference-counted blockers and edits penalties and
    /// tags over world-space regions, keeping connections consistent. A node is traversable
    /// (<see cref="GraphNode.IsTraversable"/>) when it is scanned walkable AND has no blocker; every query
    /// (<see cref="IsWalkable"/>, connections, nearest-node search, A*) uses that effective value, while
    /// <c>GetNode(i).Walkable</c> stays the raw scan value. Blockers belong to this graph object, so building a
    /// new graph (a full rescan) starts without them.
    /// </remarks>
    public sealed class GridGraph : IUpdatableGraph {
        #region Constants
        /// <summary>Base cost of an orthogonal step.</summary>
        public const int StraightCost = 1000;

        /// <summary>Base cost of a diagonal step (about 1000 * sqrt(2)).</summary>
        public const int DiagonalCost = 1414;
        #endregion

        #region Private Fields
        private readonly Dictionary<int, BlockerRecord> blockers = new Dictionary<int, BlockerRecord>();
        private int nextBlockerId = 1;

        // The cell rectangle a blocker covers, remembered so removal never depends on converting bounds again.
        private readonly struct BlockerRecord {
            public readonly GridCoord Min;
            public readonly GridCoord Max;

            public BlockerRecord(GridCoord min, GridCoord max) {
                Min = min;
                Max = max;
            }
        }
        private readonly GraphNode[] nodes;
        private readonly Quaternion inverseRotation;
        #endregion

        #region Properties
        public GridSettings Settings { get; }
        public int Width => Settings.Width;
        public int Depth => Settings.Depth;
        public int NodeCount => nodes.Length;
        #endregion

        #region Constructor
        /// <exception cref="ArgumentException">Settings were not created through the validated constructor (default struct).</exception>
        public GridGraph(GridSettings settings) {
            if (settings.Width < 1 || settings.Depth < 1)
                throw new ArgumentException("Settings are uninitialised (width/depth < 1).", nameof(settings));

            Settings = settings;
            inverseRotation = Quaternion.Inverse(settings.Rotation);
            nodes = new GraphNode[settings.NodeCount];
            for (int i = 0; i < nodes.Length; i++) nodes[i] = new GraphNode { Walkable = true };
            RecalculateConnections();
        }
        #endregion

        #region Coordinate / Index Conversion
        /// <summary>True if the coordinate lies inside the grid.</summary>
        public bool InBounds(GridCoord coord) => (uint)coord.X < (uint)Width && (uint)coord.Z < (uint)Depth;

        /// <summary>Converts a coordinate to a node index, returning false when out of bounds.</summary>
        public bool TryGetIndex(GridCoord coord, out int index) {
            if (!InBounds(coord)) {
                index = -1;
                return false;
            }

            index = coord.Z * Width + coord.X;
            return true;
        }

        /// <exception cref="ArgumentOutOfRangeException">Coordinate is outside the grid.</exception>
        public int ToIndex(GridCoord coord) {
            if (!TryGetIndex(coord, out int index))
                throw new ArgumentOutOfRangeException(nameof(coord), coord, $"Coordinate is outside the {Width}x{Depth} grid.");
            return index;
        }

        /// <exception cref="ArgumentOutOfRangeException">Index is not a valid node index.</exception>
        public GridCoord IndexToCoord(int index) {
            ValidateIndex(index);
            return new GridCoord(index % Width, index / Width);
        }
        #endregion

        #region World Conversion
        /// <summary>
        /// Maps a world position to the cell containing it. Returns false for positions
        /// outside the grid footprint or with non-finite components. Height is ignored.
        /// </summary>
        public bool TryWorldToCoord(Vector3 world, out GridCoord coord) {
            coord = default;
            if (!float.IsFinite(world.x) || !float.IsFinite(world.y) || !float.IsFinite(world.z)) return false;

            Vector3 local = inverseRotation * (world - Settings.Origin);
            float fx = local.x / Settings.NodeSize;
            float fz = local.z / Settings.NodeSize;

            // Written as a positive range test so NaN also fails. Range is checked in float
            // space first so huge values can never overflow the int cast below.
            if (!(fx >= 0f && fx < Width && fz >= 0f && fz < Depth)) return false;

            coord = new GridCoord((int)fx, (int)fz);
            return true;
        }

        /// <summary>Maps a world position straight to a node index. See <see cref="TryWorldToCoord"/>.</summary>
        public bool TryWorldToIndex(Vector3 world, out int index) {
            if (TryWorldToCoord(world, out GridCoord coord)) return TryGetIndex(coord, out index);
            index = -1;
            return false;
        }

        /// <summary>World position of a cell's centre at the given local height.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Coordinate is outside the grid.</exception>
        public Vector3 CellCenterToWorld(GridCoord coord, float localHeight = 0f) {
            if (!InBounds(coord))
                throw new ArgumentOutOfRangeException(nameof(coord), coord, $"Coordinate is outside the {Width}x{Depth} grid.");

            float size = Settings.NodeSize;
            Vector3 local = new Vector3((coord.X + 0.5f) * size, localHeight, (coord.Z + 0.5f) * size);
            return Settings.Origin + Settings.Rotation * local;
        }

        /// <summary>World position of a node, using the node's stored height.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Index is not a valid node index.</exception>
        public Vector3 NodeIndexToWorld(int index) {
            ValidateIndex(index);
            return CellCenterToWorld(IndexToCoord(index), nodes[index].Height);
        }
        #endregion

        #region Node Access
        /// <summary>Returns a copy of the node data.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Index is not a valid node index.</exception>
        public GraphNode GetNode(int index) {
            ValidateIndex(index);
            return nodes[index];
        }

        /// <summary>
        /// Replaces the node data at <paramref name="index"/>. The incoming
        /// <see cref="GraphNode.ConnectionMask"/> and <see cref="GraphNode.BlockerCount"/> are ignored (they are
        /// derived data); the node keeps its current mask until <see cref="RecalculateConnections"/> runs, and
        /// keeps its blockers.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Index is invalid, or the penalty is negative (negative costs break A*).</exception>
        public void SetNode(int index, GraphNode node) {
            ValidateIndex(index);
            if (node.Penalty < 0)
                throw new ArgumentOutOfRangeException(nameof(node), node.Penalty, "Node penalty must be >= 0.");
            node.ConnectionMask = nodes[index].ConnectionMask;
            node.BlockerCount = nodes[index].BlockerCount;
            nodes[index] = node;
        }

        /// <summary>Convenience for toggling walkability without touching other node data.</summary>
        public void SetWalkable(int index, bool walkable) {
            ValidateIndex(index);
            nodes[index].Walkable = walkable;
        }
        #endregion

        #region Connections
        /// <summary>
        /// Rebuilds every node's connection mask from current walkability, heights, connectivity and the
        /// corner-cutting and step-height settings. O(node count). Use it after bulk edits; for a small edit
        /// prefer <see cref="RecalculateConnections(GridCoord, GridCoord)"/>.
        /// </summary>
        public void RecalculateConnections() => RecalculateRect(0, 0, Width - 1, Depth - 1);

        /// <summary>
        /// Rebuilds the connection masks affected by an edit to the cells in the inclusive rectangle
        /// <paramref name="min"/>..<paramref name="max"/>: that rectangle plus a one-cell border, clamped to the
        /// grid. The corners may be given in either order and may lie outside the grid; a rectangle entirely
        /// outside the grid does nothing. Equivalent to <see cref="RecalculateConnections()"/> for those masks,
        /// at O(rectangle area) instead of O(node count).
        /// </summary>
        /// <param name="min">One corner of the edited cell rectangle (inclusive).</param>
        /// <param name="max">The opposite corner (inclusive).</param>
        public void RecalculateConnections(GridCoord min, GridCoord max) {
            // long arithmetic so int.MinValue/MaxValue corners cannot overflow when the border is added.
            long minX = Math.Max(0L, (long)Math.Min(min.X, max.X) - 1);
            long maxX = Math.Min(Width - 1L, (long)Math.Max(min.X, max.X) + 1);
            long minZ = Math.Max(0L, (long)Math.Min(min.Z, max.Z) - 1);
            long maxZ = Math.Min(Depth - 1L, (long)Math.Max(min.Z, max.Z) + 1);
            if (minX > maxX || minZ > maxZ) return;

            RecalculateRect((int)minX, (int)minZ, (int)maxX, (int)maxZ);
        }

        /// <summary>True if the node is connected to its neighbour in <paramref name="direction"/> (0-7).</summary>
        /// <exception cref="ArgumentOutOfRangeException">Invalid node index or direction.</exception>
        public bool HasConnection(int index, int direction) {
            ValidateIndex(index);
            if ((uint)direction >= GridDirections.Count)
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "Direction must be in [0, 8).");
            return (nodes[index].ConnectionMask & (1 << direction)) != 0;
        }

        /// <summary>
        /// Gets the index of the connected neighbour in <paramref name="direction"/>, or false
        /// when that connection does not exist.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Invalid node index or direction.</exception>
        public bool TryGetNeighbor(int index, int direction, out int neighborIndex) {
            if (!HasConnection(index, direction)) {
                neighborIndex = -1;
                return false;
            }

            neighborIndex = index + GridDirections.Z(direction) * Width + GridDirections.X(direction);
            return true;
        }
        #endregion

        #region IPathGraph
        public int MaxNeighbors => Settings.Connectivity == GridConnectivity.EightWay
            ? GridDirections.Count
            : GridDirections.OrthogonalCount;

        /// <summary>Effective walkability: scanned walkable and not covered by a blocker.</summary>
        public bool IsWalkable(int index) {
            ValidateIndex(index);
            return nodes[index].IsTraversable;
        }

        public int GetPenalty(int index) {
            ValidateIndex(index);
            return nodes[index].Penalty;
        }

        public byte GetTag(int index) {
            ValidateIndex(index);
            return nodes[index].Tag;
        }

        /// <summary>
        /// Writes the node's connected neighbours (per its connection mask) with costs 1000
        /// (orthogonal) or 1414 (diagonal).
        /// </summary>
        /// <exception cref="ArgumentException">Buffer is smaller than the maximum neighbour count.</exception>
        public int GetNeighbors(int index, Span<Neighbor> buffer) {
            ValidateIndex(index);
            int max = MaxNeighbors;
            if (buffer.Length < max)
                throw new ArgumentException($"Buffer must hold at least {max} neighbours.", nameof(buffer));

            int mask = nodes[index].ConnectionMask;
            int count = 0;
            for (int d = 0; d < max; d++) {
                if ((mask & (1 << d)) == 0) continue;

                int neighbor = index + GridDirections.Z(d) * Width + GridDirections.X(d);
                int cost = d >= GridDirections.OrthogonalCount ? DiagonalCost : StraightCost;
                buffer[count++] = new Neighbor(neighbor, cost);
            }

            return count;
        }

        /// <summary>
        /// Octile distance for eight-way grids, Manhattan for four-way. Ignores penalties, so it
        /// never overestimates the true cost (admissible and consistent).
        /// </summary>
        public int EstimateCost(int from, int to) {
            ValidateIndex(from);
            ValidateIndex(to);
            int dx = Math.Abs(from % Width - to % Width);
            int dz = Math.Abs(from / Width - to / Width);
            int cost = StraightCost * (dx + dz);
            if (Settings.Connectivity == GridConnectivity.EightWay)
                cost -= (2 * StraightCost - DiagonalCost) * Math.Min(dx, dz);
            return cost;
        }
        #endregion

        #region ISpatialGraph
        public float NodeSpacing => Settings.NodeSize;

        public Vector3 GetNodePosition(int index) => NodeIndexToWorld(index);

        public bool TryGetNode(Vector3 position, out int index) => TryWorldToIndex(position, out index);

        /// <summary>
        /// Scans the cells that could lie within <paramref name="maxDistance"/> of the position (measured
        /// on the grid plane, height ignored, to cell centres) and returns the closest walkable cell
        /// allowed by the filter. Ties go to the lowest node index. The position may be outside the grid.
        /// </summary>
        public bool TryFindNearestTraversableNode(Vector3 position, float maxDistance, PathfindingFilter filter, out int index) {
            index = -1;
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)) return false;
            if (!(maxDistance >= 0f) || float.IsInfinity(maxDistance)) return false;

            Vector3 local = inverseRotation * (position - Settings.Origin);
            double size = Settings.NodeSize;
            double cx = local.x / size, cz = local.z / size, radius = maxDistance / size;

            if (!CellRange(cx, radius, Width, out int minX, out int maxX)) return false;
            if (!CellRange(cz, radius, Depth, out int minZ, out int maxZ)) return false;

            const double Epsilon = 1e-5; // absorbs float noise so exact ties and exact-radius hits are stable
            double limit = radius * radius + Epsilon;
            double bestDistance = double.MaxValue;

            for (int z = minZ; z <= maxZ; z++) {
                for (int x = minX; x <= maxX; x++) {
                    int candidate = z * Width + x;
                    if (!nodes[candidate].IsTraversable) continue;
                    if (filter != null && !filter.IsAllowed(nodes[candidate].Tag)) continue;

                    double dx = x + 0.5 - cx, dz = z + 0.5 - cz;
                    double distance = dx * dx + dz * dz;
                    if (distance > limit || distance >= bestDistance - Epsilon) continue;

                    bestDistance = distance;
                    index = candidate;
                }
            }

            return index != -1;
        }

        // Cells whose centre (i + 0.5) can be within `radius` of `center`, clamped to [0, count).
        private static bool CellRange(double center, double radius, int count, out int min, out int max) {
            double lo = Math.Floor(center - radius - 0.5);
            double hi = Math.Ceiling(center + radius - 0.5);
            if (hi < 0 || lo > count - 1) {
                min = max = 0;
                return false;
            }

            min = (int)Math.Max(lo, 0);
            max = (int)Math.Min(hi, count - 1);
            return true;
        }
        #endregion

        #region Runtime updates (IUpdatableGraph)
        /// <summary>
        /// Applies a runtime edit immediately: blockers are added or removed (reference counted), or penalties and
        /// tags are set, over the cells the update's region overlaps. Connections are rebuilt for exactly the
        /// affected cells and their border before this returns. Heights are ignored when mapping a region to cells.
        /// </summary>
        /// <returns>What changed; <see cref="GraphUpdateResult.None"/> when nothing did.</returns>
        public GraphUpdateResult Apply(in GraphUpdate update) {
            switch (update.Kind) {
                case GraphUpdateKind.AddBlocker: return AddBlocker(update.Region);
                case GraphUpdateKind.RemoveBlocker: return RemoveBlocker(update.Blocker);
                case GraphUpdateKind.SetPenalty: return EditNodes(update.Region, true, update.Penalty, 0);
                case GraphUpdateKind.SetTag: return EditNodes(update.Region, false, 0, update.Tag);
                default: return GraphUpdateResult.None;
            }
        }

        /// <summary>
        /// Finds the inclusive rectangle of cells a world-space region overlaps. The region is mapped into the
        /// grid's own frame, so rotated grids work (a region that is not aligned with the grid is covered by its
        /// bounding rectangle, which can include a few extra cells). Height is ignored, like
        /// <see cref="TryWorldToCoord"/>. A region that only touches a cell's edge does not include that cell,
        /// and a zero-size region covers the single cell containing it. The rectangle is clamped to the grid.
        /// </summary>
        /// <returns>False if the region is not finite or lies entirely outside the grid.</returns>
        public bool TryGetCellRect(Bounds region, out GridCoord min, out GridCoord max) {
            min = max = default;

            Vector3 centre = region.center, extents = region.extents;
            if (!IsFinite(centre) || !IsFinite(extents)) return false;

            float lowX = float.MaxValue, highX = float.MinValue, lowZ = float.MaxValue, highZ = float.MinValue;
            for (int corner = 0; corner < 8; corner++) {
                Vector3 world = centre + new Vector3(
                    (corner & 1) == 0 ? -extents.x : extents.x,
                    (corner & 2) == 0 ? -extents.y : extents.y,
                    (corner & 4) == 0 ? -extents.z : extents.z);
                Vector3 local = inverseRotation * (world - Settings.Origin);
                lowX = Math.Min(lowX, local.x);
                highX = Math.Max(highX, local.x);
                lowZ = Math.Min(lowZ, local.z);
                highZ = Math.Max(highZ, local.z);
            }

            const double Epsilon = 1e-4; // absorbs float noise so bounds that line up with cell edges are stable
            double size = Settings.NodeSize;
            double firstX = Math.Floor(lowX / size + Epsilon), lastX = Math.Ceiling(highX / size - Epsilon) - 1;
            double firstZ = Math.Floor(lowZ / size + Epsilon), lastZ = Math.Ceiling(highZ / size - Epsilon) - 1;
            if (lastX < firstX) lastX = firstX; // zero-size region: the cell containing it
            if (lastZ < firstZ) lastZ = firstZ;

            if (lastX < 0 || firstX > Width - 1 || lastZ < 0 || firstZ > Depth - 1) return false;

            min = new GridCoord((int)Math.Max(firstX, 0.0), (int)Math.Max(firstZ, 0.0));
            max = new GridCoord((int)Math.Min(lastX, Width - 1.0), (int)Math.Min(lastZ, Depth - 1.0));
            return true;
        }
        #endregion

        #region Private API
        private GraphUpdateResult AddBlocker(Bounds region) {
            if (!TryGetCellRect(region, out GridCoord min, out GridCoord max)) return GraphUpdateResult.None;

            int changed = 0;
            bool madeWorse = false;
            for (int z = min.Z; z <= max.Z; z++) {
                for (int x = min.X; x <= max.X; x++) {
                    ref GraphNode node = ref nodes[z * Width + x];
                    if (node.IsTraversable) madeWorse = true; // already-blocked cells change nothing for routes
                    node.BlockerCount++;
                    changed++;
                }
            }

            int id = nextBlockerId++;
            blockers.Add(id, new BlockerRecord(min, max));
            RecalculateConnections(min, max);
            return new GraphUpdateResult(changed, CellRectBounds(min, max), madeWorse, false, new BlockerHandle(id));
        }

        private GraphUpdateResult RemoveBlocker(BlockerHandle handle) {
            if (!blockers.TryGetValue(handle.Id, out BlockerRecord record)) return GraphUpdateResult.None;
            blockers.Remove(handle.Id);

            int changed = 0;
            bool madeBetter = false;
            for (int z = record.Min.Z; z <= record.Max.Z; z++) {
                for (int x = record.Min.X; x <= record.Max.X; x++) {
                    ref GraphNode node = ref nodes[z * Width + x];
                    node.BlockerCount--;
                    if (node.IsTraversable) madeBetter = true; // only cells that are now open can improve routes
                    changed++;
                }
            }

            RecalculateConnections(record.Min, record.Max);
            return new GraphUpdateResult(changed, CellRectBounds(record.Min, record.Max), false, madeBetter);
        }

        private GraphUpdateResult EditNodes(Bounds region, bool setPenalty, int penalty, byte tag) {
            if (!TryGetCellRect(region, out GridCoord min, out GridCoord max)) return GraphUpdateResult.None;

            int changed = 0;
            bool madeWorse = false, madeBetter = false;
            for (int z = min.Z; z <= max.Z; z++) {
                for (int x = min.X; x <= max.X; x++) {
                    ref GraphNode node = ref nodes[z * Width + x];
                    if (setPenalty) {
                        if (node.Penalty == penalty) continue;
                        if (penalty > node.Penalty) madeWorse = true;
                        else madeBetter = true;
                        node.Penalty = penalty;
                    } else {
                        if (node.Tag == tag) continue;
                        madeWorse = madeBetter = true; // whether a re-tag hurts depends on each agent's filter
                        node.Tag = tag;
                    }

                    changed++;
                }
            }

            return changed == 0
                ? GraphUpdateResult.None
                : new GraphUpdateResult(changed, CellRectBounds(min, max), madeWorse, madeBetter);
        }

        // World-space box around a cell rectangle, spanning the heights of the nodes inside it.
        private Bounds CellRectBounds(GridCoord min, GridCoord max) {
            float low = float.MaxValue, high = float.MinValue;
            for (int z = min.Z; z <= max.Z; z++) {
                for (int x = min.X; x <= max.X; x++) {
                    float height = nodes[z * Width + x].Height;
                    low = Math.Min(low, height);
                    high = Math.Max(high, height);
                }
            }

            float size = Settings.NodeSize;
            float x0 = min.X * size, x1 = (max.X + 1) * size, z0 = min.Z * size, z1 = (max.Z + 1) * size;

            Bounds bounds = new Bounds(LocalToWorld(new Vector3(x0, low, z0)), Vector3.zero);
            bounds.Encapsulate(LocalToWorld(new Vector3(x1, low, z0)));
            bounds.Encapsulate(LocalToWorld(new Vector3(x0, low, z1)));
            bounds.Encapsulate(LocalToWorld(new Vector3(x1, low, z1)));
            bounds.Encapsulate(LocalToWorld(new Vector3(x0, high, z0)));
            bounds.Encapsulate(LocalToWorld(new Vector3(x1, high, z0)));
            bounds.Encapsulate(LocalToWorld(new Vector3(x0, high, z1)));
            bounds.Encapsulate(LocalToWorld(new Vector3(x1, high, z1)));
            return bounds;
        }

        private Vector3 LocalToWorld(Vector3 local) => Settings.Origin + Settings.Rotation * local;

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        private void RecalculateRect(int minX, int minZ, int maxX, int maxZ) {
            int directionCount = Settings.Connectivity == GridConnectivity.EightWay
                ? GridDirections.Count
                : GridDirections.OrthogonalCount;

            for (int z = minZ; z <= maxZ; z++) {
                for (int x = minX; x <= maxX; x++) {
                    nodes[z * Width + x].ConnectionMask = ComputeMask(x, z, directionCount);
                }
            }
        }

        private byte ComputeMask(int x, int z, int directionCount) {
            if (!IsWalkableAt(x, z)) return 0;

            int index = z * Width + x;
            int mask = 0;
            for (int d = 0; d < directionCount; d++) {
                int nx = x + GridDirections.X(d), nz = z + GridDirections.Z(d);
                if (!IsWalkableAt(nx, nz)) continue;
                if (!StepAllowed(index, nz * Width + nx)) continue;

                if (d >= GridDirections.OrthogonalCount) {
                    GridDirections.GetDiagonalComponents(d, out int a, out int b);
                    bool aOpen = IsWalkableAt(x + GridDirections.X(a), z + GridDirections.Z(a));
                    bool bOpen = IsWalkableAt(x + GridDirections.X(b), z + GridDirections.Z(b));
                    bool allowed = Settings.AllowCornerCutting ? (aOpen || bOpen) : (aOpen && bOpen);
                    if (!allowed) continue;
                }

                mask |= 1 << d;
            }

            return (byte)mask;
        }

        private bool IsWalkableAt(int x, int z) =>
            (uint)x < (uint)Width && (uint)z < (uint)Depth && nodes[z * Width + x].IsTraversable;

        // Symmetric by construction (absolute difference), so connections stay symmetric. Infinity means no limit.
        private bool StepAllowed(int from, int to) {
            float limit = Settings.MaxStepHeight;
            return float.IsPositiveInfinity(limit) || Math.Abs(nodes[from].Height - nodes[to].Height) <= limit;
        }

        private void ValidateIndex(int index) {
            if ((uint)index >= (uint)nodes.Length)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Index must be in [0, {nodes.Length}).");
        }
        #endregion
    }
}