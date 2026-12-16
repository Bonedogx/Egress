using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public sealed class BehaviourTreeGraphAdapter : AIGraphEditorAdapter {
        private const string RootTypeId = "bt.root";

        public override AIGraphType GraphType => AIGraphType.BehaviourTree;

        public override string DisplayName => "Behavior Tree";

        public override bool CanCreateNode(AIGraphAsset asset, AIGraphNodeDescriptor descriptor) {
            if (descriptor.TypeId != RootTypeId)
                return true;

            return asset != null && !asset.Nodes.Any(node => node.TypeId == RootTypeId);
        }

        public override Port.Capacity GetPortCapacity(AIGraphNodeDescriptor descriptor, Direction direction) {
            if (direction == Direction.Input)
                return Port.Capacity.Single;

            if (descriptor.TypeId == RootTypeId)
                return Port.Capacity.Single;

            return Port.Capacity.Multi;
        }

        public override bool CanConnect(AIGraphAsset asset, Port startPort, Port candidatePort) {
            if (!base.CanConnect(asset, startPort, candidatePort))
                return false;

            Port outputPort = startPort.direction == Direction.Output ? startPort : candidatePort;

            Port inputPort = startPort.direction == Direction.Input ? startPort : candidatePort;

            if (outputPort.node is not AIGraphNodeView outputNode)
                return false;

            if (inputPort.node is not AIGraphNodeView inputNode)
                return false;

            return !WouldCreateCycle(asset, outputNode.Data.Id, inputNode.Data.Id);
        }

        #region Validation

        public override IReadOnlyList<AIGraphValidationIssue> Validate(AIGraphAsset asset) {
            List<AIGraphValidationIssue> issues = new();

            if (asset == null)
                return issues;

            if (asset.Nodes.Count == 0) {
                issues.Add(new AIGraphValidationIssue(AIGraphValidationSeverity.Error, "Behavior Tree has no nodes."));

                return issues;
            }

            ValidateBlackboardNodes(asset, issues);

            // Detect missing and duplicate node IDs.

            foreach (var group in asset.Nodes.GroupBy(node => node.Id)) {
                if (string.IsNullOrWhiteSpace(group.Key)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error, "One or more nodes have an empty ID."));
                    continue;
                }

                if (group.Count() > 1) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error, $"Duplicate node ID: {group.Key}"));
                }
            }

            Dictionary<string, AIGraphNodeData> nodes =
                asset.Nodes
                    .Where(node => !string.IsNullOrWhiteSpace(node.Id))
                    .GroupBy(node => node.Id)
                    .ToDictionary(
                        group
                            => group.Key, group
                            => group.First());

            Dictionary<string, AIGraphNodeDescriptor> descriptors = new();

            foreach (AIGraphNodeData node in nodes.Values) {
                if (!AIGraphNodeRegistry.TryGetNode(GraphType, node.TypeId, out AIGraphNodeDescriptor descriptor)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Warning, $"Unknown node type: {node.TypeId}", node.Id));

                    continue;
                }

                descriptors[node.Id] = descriptor;
            }

            // Locate the Root.

            List<AIGraphNodeData> roots = asset.Nodes
                .Where(node => node.TypeId == RootTypeId)
                .ToList();

            if (roots.Count == 0) {
                issues.Add(new AIGraphValidationIssue(
                    AIGraphValidationSeverity.Error,
                    "Behavior Tree does not have a Root node."));
            }
            else if (roots.Count > 1) {
                issues.Add(new AIGraphValidationIssue(
                    AIGraphValidationSeverity.Error,
                    "Behavior Tree can only contain one Root node."));
            }

            Dictionary<string, List<string>> children =
                nodes.Keys.ToDictionary(
                    id => id,
                    _ => new List<string>());

            Dictionary<string, int> parentCounts =
                nodes.Keys.ToDictionary(
                    id => id,
                    _ => 0);

            Dictionary<string, int> childCounts =
                nodes.Keys.ToDictionary(
                    id => id,
                    _ => 0);

            HashSet<string> uniqueConnections = new();

            // Validate edges and build hierarchy data.

            foreach (AIGraphEdgeData edge in asset.Edges) {
                if (!nodes.ContainsKey(edge.OutputNodeId) ||
                    !nodes.ContainsKey(edge.InputNodeId)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        "Connection references a missing node."));

                    continue;
                }

                string connectionKey =
                    $"{edge.OutputNodeId}:{edge.OutputPortId}>" +
                    $"{edge.InputNodeId}:{edge.InputPortId}";

                if (!uniqueConnections.Add(connectionKey)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        "Duplicate connection detected.",
                        edge.InputNodeId));

                    continue;
                }

                AIGraphNodeDescriptor outputDescriptor =
                    descriptors.TryGetValue(
                        edge.OutputNodeId,
                        out var outDescriptor)
                        ? outDescriptor
                        : null;

                AIGraphNodeDescriptor inputDescriptor =
                    descriptors.TryGetValue(
                        edge.InputNodeId,
                        out var inDescriptor)
                        ? inDescriptor
                        : null;

                if (edge.OutputPortId != AIGraphNodeView.OutputPortId ||
                    (outputDescriptor != null &&
                     !outputDescriptor.HasOutput)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        "Connection uses an invalid output port.",
                        edge.OutputNodeId));
                }

                if (edge.InputPortId != AIGraphNodeView.InputPortId ||
                    (inputDescriptor != null &&
                     !inputDescriptor.HasInput)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        "Connection uses an invalid input port.",
                        edge.InputNodeId));
                }

                children[edge.OutputNodeId].Add(edge.InputNodeId);

                childCounts[edge.OutputNodeId]++;
                parentCounts[edge.InputNodeId]++;
            }

            // Every node can have only one parent.

            foreach (var pair in parentCounts) {
                if (pair.Value <= 1)
                    continue;

                issues.Add(new AIGraphValidationIssue(
                    AIGraphValidationSeverity.Error,
                    "Node has multiple parents.",
                    pair.Key));
            }

            // Root-specific checks.

            if (roots.Count == 1 &&
                !string.IsNullOrWhiteSpace(roots[0].Id)) {
                AIGraphNodeData root = roots[0];

                if (parentCounts.TryGetValue(root.Id, out int rootParents) &&
                    rootParents > 0) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        "Root node cannot have a parent.",
                        root.Id));
                }

                if (childCounts.TryGetValue(root.Id, out int rootChildren)) {
                    if (rootChildren == 0) {
                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Warning,
                            "Root node is not connected to any children.",
                            root.Id));
                    }
                    else if (rootChildren > 1) {
                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Error,
                            "Root can only have one child.",
                            root.Id));
                    }
                }

                // Warn about nodes that cannot be reached from Root.

                HashSet<string> reachable = GetReachableNodes(
                    root.Id,
                    children);

                foreach (AIGraphNodeData node in nodes.Values) {
                    if (node.Id == root.Id || reachable.Contains(node.Id))
                        continue;

                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Warning,
                        "Node is not reachable from Root.",
                        node.Id));
                }
            }

            // Detect cycles anywhere in the graph.

            if (ContainsCycle(children)) {
                issues.Add(new AIGraphValidationIssue(
                    AIGraphValidationSeverity.Error,
                    "Behavior Tree contains circular connections."));
            }

            return issues;
        }

        private static HashSet<string> GetReachableNodes(
            string startId,
            Dictionary<string, List<string>> children) {
            HashSet<string> visited = new();
            Stack<string> pending = new();

            pending.Push(startId);

            while (pending.Count > 0) {
                string current = pending.Pop();

                if (!visited.Add(current))
                    continue;

                if (!children.TryGetValue(current, out var childNodes))
                    continue;

                foreach (string child in childNodes)
                    pending.Push(child);
            }

            return visited;
        }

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

            if (children.TryGetValue(nodeId, out var childNodes)) {
                foreach (string child in childNodes) {
                    if (Visit(child, children, visited, active))
                        return true;
                }
            }

            active.Remove(nodeId);

            return false;
        }

        private static bool WouldCreateCycle(
            AIGraphAsset asset,
            string parentId,
            string childId) {
            if (parentId == childId)
                return true;

            Dictionary<string, List<string>> adjacency =
                asset.Nodes
                    .Where(node => !string.IsNullOrWhiteSpace(node.Id))
                    .GroupBy(node => node.Id)
                    .ToDictionary(
                        group => group.Key,
                        _ => new List<string>());

            foreach (AIGraphEdgeData edge in asset.Edges) {
                if (adjacency.TryGetValue(
                        edge.OutputNodeId,
                        out var childNodes) &&
                    adjacency.ContainsKey(edge.InputNodeId)) {
                    childNodes.Add(edge.InputNodeId);
                }
            }

            HashSet<string> visited = new();
            Stack<string> pending = new();

            pending.Push(childId);

            while (pending.Count > 0) {
                string current = pending.Pop();

                if (current == parentId)
                    return true;

                if (!visited.Add(current))
                    continue;

                if (!adjacency.TryGetValue(
                        current,
                        out var childNodes))
                    continue;

                foreach (string child in childNodes)
                    pending.Push(child);
            }

            return false;
        }

        #endregion

        private sealed class BlackboardKeyUsage {
            public string NodeId { get; }
            public AnyValue.ValueType ValueType { get; }
            public bool IsWrite { get; }

            public BlackboardKeyUsage(
                string nodeId,
                AnyValue.ValueType valueType,
                bool isWrite) {
                NodeId = nodeId;
                ValueType = valueType;
                IsWrite = isWrite;
            }
        }

        private static void ValidateBlackboardNodes(
            AIGraphAsset asset,
            List<AIGraphValidationIssue> issues) {
            Dictionary<string, List<BlackboardKeyUsage>> usages =
                new(StringComparer.Ordinal);

            foreach (AIGraphNodeData node in asset.Nodes) {
                string keyName;
                AnyValue.ValueType valueType;
                bool isWrite;

                if (node.Settings is BlackboardConditionNodeSettings condition) {
                    keyName = condition.KeyName;
                    valueType = condition.ExpectedValue.type;
                    isWrite = false;

                    if (!BlackboardValueComparison.IsOperatorSupported(
                            valueType,
                            condition.ComparisonOperator)) {
                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Error,
                            $"Operator '{condition.ComparisonOperator}' is not " +
                            $"supported for type '{valueType}'.",
                            node.Id));
                    }
                }
                else if (node.Settings is BlackboardSetValueNodeSettings setValue) {
                    keyName = setValue.KeyName;
                    valueType = setValue.AssignedValue.type;
                    isWrite = true;
                }
                else {
                    continue;
                }

                // Validate key name.

                if (string.IsNullOrWhiteSpace(keyName)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        "Blackboard key name cannot be empty.",
                        node.Id));

                    continue;
                }

                // Validate serialized value type.

                if (!Enum.IsDefined(typeof(AnyValue.ValueType), valueType)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        $"Unsupported Blackboard value type: {valueType}.",
                        node.Id));

                    continue;
                }

                if (!usages.TryGetValue(keyName, out var keyUsages)) {
                    keyUsages = new List<BlackboardKeyUsage>();
                    usages.Add(keyName, keyUsages);
                }

                keyUsages.Add(new BlackboardKeyUsage(
                    node.Id,
                    valueType,
                    isWrite));
            }

            // Validate consistency between readers and writers.

            foreach (var pair in usages) {
                string keyName = pair.Key;
                List<BlackboardKeyUsage> keyUsages = pair.Value;

                HashSet<AnyValue.ValueType> usedTypes =
                    new(keyUsages.Select(usage => usage.ValueType));

                if (usedTypes.Count > 1) {
                    foreach (BlackboardKeyUsage usage in keyUsages) {
                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Error,
                            $"Blackboard key '{keyName}' is used with " +
                            "inconsistent value types. Readers and writers " +
                            "must use the same type.",
                            usage.NodeId));
                    }

                    continue;
                }

                // A read-only key must be initialized externally.

                bool hasWriter = keyUsages.Any(usage => usage.IsWrite);

                if (!hasWriter) {
                    foreach (BlackboardKeyUsage usage in keyUsages) {
                        if (usage.IsWrite)
                            continue;

                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Info,
                            $"Blackboard key '{keyName}' is not written " +
                            "by this graph. Ensure it is initialized by " +
                            "Blackboard Data or external runtime code.",
                            usage.NodeId));
                    }
                }
            }
        }
    }
}