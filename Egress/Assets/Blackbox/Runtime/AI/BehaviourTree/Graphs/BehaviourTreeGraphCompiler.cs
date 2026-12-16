using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.Graphs;

namespace Blackbox.Runtime.AI.BehaviourTree.Graphs {
    public static class BehaviourTreeGraphCompiler {
        private const string RootTypeId = "bt.root";
        private const string InputPortId = "input";
        private const string OutputPortId = "output";

        public static BehaviourTreeCompilationResult Compile(
            AIGraphAsset asset,
            BehaviourTreeBuildContext context) {
            List<string> errors = new();

            if (asset == null) {
                errors.Add("Behavior Tree graph asset is null.");
                return BehaviourTreeCompilationResult.Failure(errors);
            }

            if (context == null) {
                errors.Add("Behavior Tree build context is null.");
                return BehaviourTreeCompilationResult.Failure(errors);
            }

            if (asset.GraphType != AIGraphType.BehaviourTree) {
                errors.Add(
                    "Cannot compile a graph that is not a Behavior Tree.");

                return BehaviourTreeCompilationResult.Failure(errors);
            }

            if (asset.Nodes.Count == 0) {
                errors.Add("Behavior Tree contains no nodes.");
                return BehaviourTreeCompilationResult.Failure(errors);
            }

            // Build node lookup.

            foreach (var group in asset.Nodes.GroupBy(node => node.Id)) {
                if (string.IsNullOrWhiteSpace(group.Key)) {
                    errors.Add("A node has an empty ID.");
                    continue;
                }

                if (group.Count() > 1) {
                    errors.Add($"Duplicate node ID: {group.Key}");
                }
            }

            Dictionary<string, AIGraphNodeData> nodes =
                asset.Nodes
                    .Where(node => !string.IsNullOrWhiteSpace(node.Id))
                    .GroupBy(node => node.Id)
                    .ToDictionary(
                        group => group.Key,
                        group => group.First());

            if (errors.Count > 0)
                return BehaviourTreeCompilationResult.Failure(errors);

            // Find the root.

            List<AIGraphNodeData> roots = nodes.Values
                .Where(node => node.TypeId == RootTypeId)
                .ToList();

            if (roots.Count != 1) {
                errors.Add(
                    "Behavior Tree must have exactly one Root node.");

                return BehaviourTreeCompilationResult.Failure(errors);
            }

            AIGraphNodeData root = roots[0];

            // Validate all node builders.

            Dictionary<string, IBehaviourTreeGraphNodeBuilder> builders = new();

            foreach (AIGraphNodeData node in nodes.Values) {
                if (node.Settings is not IBehaviourTreeGraphNodeBuilder builder) {
                    errors.Add(
                        $"Node '{node.DisplayName}' has no valid runtime builder.");

                    continue;
                }

                builders.Add(node.Id, builder);
            }

            if (errors.Count > 0)
                return BehaviourTreeCompilationResult.Failure(errors);

            // Build adjacency and parent lookup.

            Dictionary<string, List<string>> children =
                nodes.Keys.ToDictionary(
                    id => id,
                    _ => new List<string>());

            Dictionary<string, int> parentCounts =
                nodes.Keys.ToDictionary(
                    id => id,
                    _ => 0);

            HashSet<string> uniqueConnections = new();

            foreach (AIGraphEdgeData edge in asset.Edges) {
                if (!nodes.ContainsKey(edge.OutputNodeId) ||
                    !nodes.ContainsKey(edge.InputNodeId)) {
                    errors.Add(
                        "A connection references a missing node.");

                    continue;
                }

                if (edge.OutputPortId != OutputPortId ||
                    edge.InputPortId != InputPortId) {
                    errors.Add(
                        $"Connection '{edge.Id}' references an invalid port.");

                    continue;
                }

                string connectionKey =
                    $"{edge.OutputNodeId}>{edge.InputNodeId}";

                if (!uniqueConnections.Add(connectionKey)) {
                    errors.Add("Duplicate connection detected.");
                    continue;
                }

                children[edge.OutputNodeId].Add(edge.InputNodeId);
                parentCounts[edge.InputNodeId]++;
            }

            if (errors.Count > 0)
                return BehaviourTreeCompilationResult.Failure(errors);

            // Sort children by their visual graph position.
            // Smaller Y values appear higher in the graph.
            // This determines execution order for Sequences and Selectors.

            SortChildrenByVisualPosition(children, nodes);

            // Validate hierarchy.

            foreach (var pair in parentCounts) {
                AIGraphNodeData node = nodes[pair.Key];

                if (node.Id == root.Id) {
                    if (pair.Value != 0) {
                        errors.Add("Root cannot have a parent.");
                    }
                }
                else if (pair.Value != 1) {
                    errors.Add(
                        $"Node '{node.DisplayName}' must have exactly one parent.");
                }
            }

            foreach (AIGraphNodeData node in nodes.Values) {
                int childCount = children[node.Id].Count;

                if (!builders[node.Id].ValidateChildCount(
                        childCount,
                        out string childError)) {
                    errors.Add(
                        $"{node.DisplayName}: {childError}");
                }
            }

            if (errors.Count > 0)
                return BehaviourTreeCompilationResult.Failure(errors);

            // Check cycles.

            if (ContainsCycle(children)) {
                errors.Add(
                    "Behavior Tree contains circular connections.");

                return BehaviourTreeCompilationResult.Failure(errors);
            }

            // Ensure every node is reachable from Root.

            HashSet<string> reachable =
                GetReachableNodes(root.Id, children);

            foreach (AIGraphNodeData node in nodes.Values) {
                if (!reachable.Contains(node.Id)) {
                    errors.Add(
                        $"Node '{node.DisplayName}' is not connected to Root.");
                }
            }

            if (errors.Count > 0)
                return BehaviourTreeCompilationResult.Failure(errors);

            // Compile runtime instances.

            try {
                Dictionary<string, Node> compiledNodes = new();

                Node runtimeRoot = BuildNode(
                    root,
                    context,
                    nodes,
                    children,
                    builders,
                    compiledNodes);

                if (runtimeRoot is not BehaviourTree tree) {
                    errors.Add(
                        "The Root node did not create a BehaviourTree instance.");

                    return BehaviourTreeCompilationResult.Failure(errors);
                }

                return new BehaviourTreeCompilationResult(tree, errors);
            }
            catch (Exception exception) {
                errors.Add(
                    $"Runtime compilation failed: {exception.Message}");

                return BehaviourTreeCompilationResult.Failure(errors);
            }
        }

        #region Visual Ordering

        private static void SortChildrenByVisualPosition(
            Dictionary<string, List<string>> children,
            Dictionary<string, AIGraphNodeData> nodes) {
            foreach (List<string> childIds in children.Values) {
                childIds.Sort((leftId, rightId) => {
                    AIGraphNodeData left = nodes[leftId];
                    AIGraphNodeData right = nodes[rightId];

                    // Primary ordering: top to bottom.

                    int verticalOrder =
                        left.Position.y.CompareTo(right.Position.y);

                    if (verticalOrder != 0)
                        return verticalOrder;

                    // Secondary ordering: left to right.

                    int horizontalOrder =
                        left.Position.x.CompareTo(right.Position.x);

                    if (horizontalOrder != 0)
                        return horizontalOrder;

                    // Deterministic fallback.

                    return string.CompareOrdinal(leftId, rightId);
                });
            }
        }

        #endregion

        #region Runtime Node Construction

        private static Node BuildNode(
            AIGraphNodeData nodeData,
            BehaviourTreeBuildContext context,
            Dictionary<string, AIGraphNodeData> nodes,
            Dictionary<string, List<string>> children,
            Dictionary<string, IBehaviourTreeGraphNodeBuilder> builders,
            Dictionary<string, Node> compiledNodes) {
            if (compiledNodes.TryGetValue(
                    nodeData.Id,
                    out Node existing)) {
                return existing;
            }

            Node runtimeNode =
                builders[nodeData.Id].CreateRuntimeNode(context);

            if (runtimeNode == null) {
                throw new InvalidOperationException(
                    $"Node '{nodeData.DisplayName}' returned null.");
            }

            compiledNodes.Add(nodeData.Id, runtimeNode);

            foreach (string childId in children[nodeData.Id]) {
                Node runtimeChild = BuildNode(
                    nodes[childId],
                    context,
                    nodes,
                    children,
                    builders,
                    compiledNodes);

                runtimeNode.AddChild(runtimeChild);
            }

            return runtimeNode;
        }

        #endregion

        #region Graph Validation

        private static bool ContainsCycle(
            Dictionary<string, List<string>> children) {
            HashSet<string> visited = new();
            HashSet<string> active = new();

            foreach (string nodeId in children.Keys) {
                if (Visit(nodeId, children, visited, active))
                    return true;
            }

            return false;
        }

        private static bool Visit(
            string nodeId,
            Dictionary<string, List<string>> children,
            HashSet<string> visited,
            HashSet<string> active) {
            if (active.Contains(nodeId))
                return true;

            if (!visited.Add(nodeId))
                return false;

            active.Add(nodeId);

            foreach (string childId in children[nodeId]) {
                if (Visit(childId, children, visited, active))
                    return true;
            }

            active.Remove(nodeId);

            return false;
        }

        private static HashSet<string> GetReachableNodes(
            string rootId,
            Dictionary<string, List<string>> children) {
            HashSet<string> visited = new();
            Stack<string> pending = new();

            pending.Push(rootId);

            while (pending.Count > 0) {
                string current = pending.Pop();

                if (!visited.Add(current))
                    continue;

                foreach (string child in children[current])
                    pending.Push(child);
            }

            return visited;
        }

        #endregion
    }
}