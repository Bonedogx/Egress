using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.Graphs;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    /// <summary>
    /// Compiles an <see cref="AIGraphAsset"/> whose GraphType is
    /// StateMachine into a <see cref="StateMachineRuntime"/>.
    ///
    /// Graph shape:
    ///   sm.state nodes are the states. Their children (up to three,
    ///   ordered top-to-bottom in the graph) are the optional
    ///   Enter/Update/Exit action nodes.
    ///   sm.transition nodes carry a condition and a target-state id.
    ///   A transition is linked to its source state with an edge from
    ///   the state's 'source' port into the transition's 'in' port.
    ///   Transitions with no incoming edge are evaluated from every state.
    /// </summary>
    public static class StateMachineGraphCompiler {
        private const string StateTypeId = "sm.state";
        private const string TransitionTypeId = "sm.transition";
        // Port ids are fixed by AIGraphNodeView ("input"/"output").
        private const string InputPortId = "input";
        private const string OutputPortId = "output";

        public static StateMachineCompilationResult Compile(
            AIGraphAsset asset,
            StateMachineBuildContext context) {
            List<string> errors = new();

            if (asset == null) {
                errors.Add("State Machine graph asset is null.");
                return StateMachineCompilationResult.Failure(errors);
            }

            if (context == null) {
                errors.Add("State Machine build context is null.");
                return StateMachineCompilationResult.Failure(errors);
            }

            if (asset.GraphType != AIGraphType.StateMachine) {
                errors.Add(
                    "Cannot compile a graph that is not a State Machine.");

                return StateMachineCompilationResult.Failure(errors);
            }

            if (asset.Nodes.Count == 0) {
                errors.Add("State Machine contains no nodes.");
                return StateMachineCompilationResult.Failure(errors);
            }

            // Build node lookup and reject duplicate/empty ids.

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
                return StateMachineCompilationResult.Failure(errors);

            // Split into states and transitions.

            List<AIGraphNodeData> stateNodes = nodes.Values
                .Where(node => node.TypeId == StateTypeId)
                .OrderBy(node => node.Position.y)
                .ThenBy(node => node.Position.x)
                .ToList();

            List<AIGraphNodeData> transitionNodes = nodes.Values
                .Where(node => node.TypeId == TransitionTypeId)
                .ToList();

            List<AIGraphNodeData> otherNodes = nodes.Values
                .Where(node => node.TypeId != StateTypeId &&
                               node.TypeId != TransitionTypeId)
                .ToList();

            if (otherNodes.Count > 0) {
                errors.Add(
                    $"State Machine contains {otherNodes.Count} node(s) that are neither " +
                    $"states nor transitions.");
            }

            if (stateNodes.Count == 0) {
                errors.Add(
                    "State Machine must contain at least one state.");
            }

            if (errors.Count > 0)
                return StateMachineCompilationResult.Failure(errors);

            // Validate settings types.

            Dictionary<string, StateNodeSettings> states = new();
            Dictionary<string, TransitionNodeSettings> transitions = new();

            foreach (AIGraphNodeData node in stateNodes) {
                if (node.Settings is not StateNodeSettings settings) {
                    errors.Add(
                        $"State node '{node.DisplayName}' has invalid settings.");

                    continue;
                }

                states.Add(node.Id, settings);
            }

            foreach (AIGraphNodeData node in transitionNodes) {
                if (node.Settings is not TransitionNodeSettings settings) {
                    errors.Add(
                        $"Transition node '{node.DisplayName}' has invalid settings.");

                    continue;
                }

                transitions.Add(node.Id, settings);
            }

            if (errors.Count > 0)
                return StateMachineCompilationResult.Failure(errors);

            // Map every edge once, validating ports and duplicates.

            Dictionary<string, List<AIGraphEdgeData>> outgoingEdges =
                nodes.Keys.ToDictionary(id => id, _ => new List<AIGraphEdgeData>());

            Dictionary<string, List<AIGraphEdgeData>> incomingEdges =
                nodes.Keys.ToDictionary(id => id, _ => new List<AIGraphEdgeData>());

            HashSet<string> uniqueConnections = new();

            foreach (AIGraphEdgeData edge in asset.Edges) {
                if (!nodes.ContainsKey(edge.OutputNodeId) ||
                    !nodes.ContainsKey(edge.InputNodeId)) {
                    errors.Add("A connection references a missing node.");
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

                outgoingEdges[edge.OutputNodeId].Add(edge);
                incomingEdges[edge.InputNodeId].Add(edge);
            }

            if (errors.Count > 0)
                return StateMachineCompilationResult.Failure(errors);

            // Resolve each transition's source state and target state.

            Dictionary<string, string> transitionSource = new();

            foreach (AIGraphNodeData transitionNode in transitionNodes) {
                List<AIGraphEdgeData> incoming =
                    incomingEdges[transitionNode.Id];

                string sourceStateId = null;

                foreach (AIGraphEdgeData edge in incoming) {
                    if (!states.ContainsKey(edge.OutputNodeId)) {
                        errors.Add(
                            $"Transition '{transitionNode.DisplayName}' can only " +
                            "receive its source edge from a state.");

                        continue;
                    }

                    if (edge.InputPortId != InputPortId ||
                        edge.OutputPortId != OutputPortId) {
                        errors.Add(
                            $"Transition '{transitionNode.DisplayName}' has an " +
                            "invalid port reference.");

                        continue;
                    }

                    if (sourceStateId != null) {
                        errors.Add(
                            $"Transition '{transitionNode.DisplayName}' has " +
                            "multiple source states.");

                        continue;
                    }

                    sourceStateId = edge.OutputNodeId;
                }

                transitionSource.Add(transitionNode.Id, sourceStateId);
            }

            Dictionary<string, string> transitionTarget = new();

            foreach (AIGraphNodeData transitionNode in transitionNodes) {
                TransitionNodeSettings settings = transitions[transitionNode.Id];

                if (string.IsNullOrWhiteSpace(settings.TargetStateNodeId)) {
                    errors.Add(
                        $"Transition '{transitionNode.DisplayName}' has no target state.");

                    continue;
                }

                if (!states.ContainsKey(settings.TargetStateNodeId)) {
                    errors.Add(
                        $"Transition '{transitionNode.DisplayName}' targets missing state " +
                        $"'{settings.TargetStateNodeId}'.");

                    continue;
                }

                transitionTarget.Add(
                    transitionNode.Id,
                    settings.TargetStateNodeId);
            }

            if (errors.Count > 0)
                return StateMachineCompilationResult.Failure(errors);

            // Evaluate transition conditions against the context blackboard.

            Dictionary<string, Func<bool>> predicates = new();

            foreach (AIGraphNodeData transitionNode in transitionNodes) {
                TransitionNodeSettings settings = transitions[transitionNode.Id];

                try {
                    predicates.Add(
                        transitionNode.Id,
                        settings.CreateConditionPredicate(context));
                }
                catch (Exception exception) {
                    errors.Add(
                        $"Transition '{transitionNode.DisplayName}': {exception.Message}");
                }
            }

            if (errors.Count > 0)
                return StateMachineCompilationResult.Failure(errors);

            // Build runtime states with their Enter/Update/Exit actions.

            List<StateRuntime> runtimeStates = new();
            Dictionary<string, int> stateIndexById = new();

            foreach (AIGraphNodeData stateNode in stateNodes) {
                StateNodeSettings settings = states[stateNode.Id];

                List<AIGraphNodeData> children = outgoingEdges[stateNode.Id]
                    .Select(edge => nodes[edge.InputNodeId])
                    .OrderBy(child => child.Position.y)
                    .ThenBy(child => child.Position.x)
                    .ToList();

                if (!settings.ValidateChildCount(
                        children.Count,
                        out string childError)) {
                    errors.Add($"{stateNode.DisplayName}: {childError}");
                    continue;
                }

                List<BehaviourTree.IStrategy> enter = new();
                List<BehaviourTree.IStrategy> update = new();
                List<BehaviourTree.IStrategy> exit = new();

                bool failed = false;

                for (int i = 0; i < children.Count && !failed; i++) {
                    AIGraphNodeData child = children[i];

                    if (child.TypeId == StateTypeId ||
                        child.TypeId == TransitionTypeId) {
                        errors.Add(
                            $"State '{stateNode.DisplayName}' cannot contain " +
                            "another state or transition.");

                        failed = true;
                        continue;
                    }

                    try {
                        // Prefer a dedicated state action builder; otherwise
                        // fall back to any Behavior Tree node builder and wrap
                        // the produced node as a strategy.
                        BehaviourTree.IStrategy strategy;

                        if (child.Settings is IStateActionBuilder actionBuilder) {
                            strategy = actionBuilder.CreateStrategy(context);
                        }
                        else if (child.Settings is
                                     Blackbox.Runtime.AI.BehaviourTree.Graphs.IBehaviourTreeGraphNodeBuilder btBuilder) {
                            strategy = new NodeStrategy(
                                btBuilder.CreateRuntimeNode(
                                    new Blackbox.Runtime.AI.BehaviourTree.Graphs.BehaviourTreeBuildContext(
                                        context.Agent,
                                        context.Blackboard)));
                        }
                        else {
                            errors.Add(
                                $"Action node '{child.DisplayName}' cannot be used " +
                                "inside a state.");

                            failed = true;
                            continue;
                        }

                        switch (i) {
                            case 0:
                                enter.Add(strategy);
                                break;
                            case 1:
                                update.Add(strategy);
                                break;
                            case 2:
                                exit.Add(strategy);
                                break;
                        }
                    }
                    catch (Exception exception) {
                        errors.Add(
                            $"Action '{child.DisplayName}' on state " +
                            $"'{stateNode.DisplayName}': {exception.Message}");

                        failed = true;
                    }
                }

                if (failed)
                    continue;

                StateRuntime runtimeState = new(
                    stateNode.Id,
                    settings.StateName,
                    enter,
                    update,
                    exit);

                stateIndexById.Add(stateNode.Id, runtimeStates.Count);
                runtimeStates.Add(runtimeState);
            }

            if (errors.Count > 0)
                return StateMachineCompilationResult.Failure(errors);

            // Wire transitions (source index -1 means "from any state").

            List<StateTransition> stateTransitions = new();

            foreach (AIGraphNodeData transitionNode in transitionNodes) {
                string sourceStateId = transitionSource[transitionNode.Id];

                int sourceIndex = sourceStateId != null &&
                                  stateIndexById.ContainsKey(sourceStateId)
                    ? stateIndexById[sourceStateId]
                    : -1;

                StateTransition transition = new(
                    sourceIndex,
                    stateIndexById[transitionTarget[transitionNode.Id]],
                    predicates[transitionNode.Id]);

                stateTransitions.Add(transition);
            }

            // The first state (top-most in the graph) is the initial state.

            StateMachineRuntime machine = new(
                runtimeStates,
                stateTransitions,
                stateIndexById[stateNodes[0].Id]);

            return StateMachineCompilationResult.Success(machine);
        }
    }
}
