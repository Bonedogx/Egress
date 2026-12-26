using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.Graphs;
using Blackbox.Runtime.AI.StateMachine.Graphs;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    /// <summary>
    /// Editor adapter for State Machine graphs. Enforces the wiring
    /// rules the runtime compiler expects:
    ///   - a transition accepts at most one source edge, and only from
    ///     a State node;
    ///   - a state accepts at most three child action nodes;
    ///   - states cannot be nested;
    ///   - transitions cannot have children.
    /// </summary>
    public sealed class StateMachineGraphAdapter : AIGraphEditorAdapter {
        private const string StateTypeId = "sm.state";
        private const string TransitionTypeId = "sm.transition";
        private const int MaxStateChildren = 3;

        public override AIGraphType GraphType => AIGraphType.StateMachine;

        public override string DisplayName => "State Machine";

        public override Port.Capacity GetPortCapacity(
            AIGraphNodeDescriptor descriptor,
            Direction direction) {
            if (descriptor == null)
                return Port.Capacity.Single;

            if (descriptor.TypeId == TransitionTypeId)
                return direction == Direction.Input
                    ? Port.Capacity.Single
                    : Port.Capacity.Single;

            // States: single input (action nodes have one parent),
            // multi output (up to three action children).
            return direction == Direction.Input
                ? Port.Capacity.Single
                : Port.Capacity.Multi;
        }

        public override bool CanConnect(
            AIGraphAsset asset,
            Port startPort,
            Port candidatePort) {
            if (!base.CanConnect(asset, startPort, candidatePort))
                return false;

            Port outputPort = startPort.direction == Direction.Output
                ? startPort
                : candidatePort;

            Port inputPort = startPort.direction == Direction.Input
                ? startPort
                : candidatePort;

            if (outputPort.node is not AIGraphNodeView outputNode ||
                inputPort.node is not AIGraphNodeView inputNode)
                return false;

            string outputTypeId = outputNode.Data.TypeId;
            string inputTypeId = inputNode.Data.TypeId;

            // Transitions have no outgoing edges.
            if (outputTypeId == TransitionTypeId)
                return false;

            // States cannot be children of anything (no nesting).
            if (inputTypeId == StateTypeId)
                return false;

            // A transition's only incoming edge is its source edge,
            // and it must come from a state.
            if (inputTypeId == TransitionTypeId) {
                if (outputTypeId != StateTypeId)
                    return false;

                // Capacity.Single on the transition input port already
                // prevents a second source edge.
                return true;
            }

            // A state may have at most three action children.
            if (outputTypeId == StateTypeId) {
                int childCount = CountChildren(asset, outputNode.Data.Id);

                return childCount < MaxStateChildren;
            }

            return true;
        }

        public override IReadOnlyList<AIGraphValidationIssue> Validate(
            AIGraphAsset asset) {
            List<AIGraphValidationIssue> issues = new();

            if (asset == null || asset.Nodes.Count == 0)
                return issues;

            Dictionary<string, AIGraphNodeData> nodes =
                asset.Nodes
                    .Where(node => !string.IsNullOrWhiteSpace(node.Id))
                    .GroupBy(node => node.Id)
                    .ToDictionary(group => group.Key, group => group.First());

            HashSet<string> stateIds = nodes.Values
                .Where(node => node.TypeId == StateTypeId)
                .Select(node => node.Id)
                .ToHashSet();

            if (!nodes.Values.Any(node => node.TypeId == StateTypeId)) {
                issues.Add(new AIGraphValidationIssue(
                    AIGraphValidationSeverity.Error,
                    "State Machine has no states."));
            }

            foreach (AIGraphNodeData node in nodes.Values) {
                if (node.Settings is TransitionNodeSettings settings) {
                    if (string.IsNullOrWhiteSpace(settings.TargetStateNodeId)) {
                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Error,
                            $"Transition '{node.DisplayName}' has no target state.",
                            node.Id));
                    }
                    else if (!stateIds.Contains(settings.TargetStateNodeId)) {
                        issues.Add(new AIGraphValidationIssue(
                            AIGraphValidationSeverity.Error,
                            $"Transition '{node.DisplayName}' targets a missing state.",
                            node.Id));
                    }
                }
            }

            // Transitions must have at most one source edge, from a state.
            Dictionary<string, int> transitionSourceCounts = new();

            foreach (AIGraphEdgeData edge in asset.Edges) {
                if (!nodes.TryGetValue(edge.InputNodeId, out AIGraphNodeData inputNode))
                    continue;

                if (inputNode.TypeId != TransitionTypeId)
                    continue;

                int count = transitionSourceCounts.TryGetValue(
                    inputNode.Id, out int existing)
                    ? existing + 1
                    : 1;

                transitionSourceCounts[inputNode.Id] = count;

                if (count > 1) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        $"Transition '{inputNode.DisplayName}' has multiple source states.",
                        inputNode.Id));
                }

                if (!stateIds.Contains(edge.OutputNodeId)) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        $"Transition '{inputNode.DisplayName}' can only receive " +
                        "its source edge from a state.",
                        inputNode.Id));
                }
            }

            // States may have at most three children.
            Dictionary<string, int> childCounts = new();

            foreach (AIGraphEdgeData edge in asset.Edges) {
                if (!nodes.TryGetValue(edge.OutputNodeId, out AIGraphNodeData outputNode))
                    continue;

                if (outputNode.TypeId != StateTypeId)
                    continue;

                childCounts[outputNode.Id] =
                    childCounts.TryGetValue(outputNode.Id, out int count)
                        ? count + 1
                        : 1;

                if (childCounts[outputNode.Id] > MaxStateChildren) {
                    issues.Add(new AIGraphValidationIssue(
                        AIGraphValidationSeverity.Error,
                        $"State '{outputNode.DisplayName}' has more than " +
                        $"{MaxStateChildren} child action nodes.",
                        outputNode.Id));
                }
            }

            return issues;
        }

        private static int CountChildren(AIGraphAsset asset, string nodeId) {
            return asset.Edges.Count(edge => edge.OutputNodeId == nodeId);
        }
    }
}
