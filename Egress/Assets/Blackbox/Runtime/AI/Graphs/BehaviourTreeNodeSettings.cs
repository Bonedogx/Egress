using System;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using Blackbox.Runtime.AI.Graphs;
using UnityEngine;
using RuntimeNode = Blackbox.Runtime.AI.BehaviourTree.Node;
using RuntimeTree = Blackbox.Runtime.AI.BehaviourTree.BehaviourTree;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.root",
        "Root",
        "Structure",
        false,
        true,
        0)]
    public class RootNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            return new RuntimeTree(
                "Behavior Tree",
                Blackbox.Runtime.AI.BehaviourTree.Policies.RunForever);
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 1
                ? null
                : "Root must have exactly one child.";

            return childCount == 1;
        }
    }

    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.sequence",
        "Sequence",
        "Composites",
        true,
        true,
        0)]
    public class SequenceNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            return new Blackbox.Runtime.AI.BehaviourTree.Sequence(
                "Sequence");
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount > 0
                ? null
                : "Sequence must have at least one child.";

            return childCount > 0;
        }
    }

    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.selector",
        "Selector",
        "Composites",
        true,
        true,
        1)]
    public class SelectorNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            return new Blackbox.Runtime.AI.BehaviourTree.Selector(
                "Selector");
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount > 0
                ? null
                : "Selector must have at least one child.";

            return childCount > 0;
        }
    }

    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.action",
        "Action",
        "Actions",
        true,
        false,
        0)]
    public class ActionNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        [SerializeField] private string actionId;

        public string ActionId => actionId;

        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            return new Blackbox.Runtime.AI.BehaviourTree.Leaf(
                "Action",
                BehaviourTreeStrategyRegistry.CreateAction(
                    actionId,
                    context));
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Action nodes cannot have children.";

            return childCount == 0;
        }
    }

    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.condition",
        "Condition",
        "Conditions",
        true,
        false,
        0)]
    public class ConditionNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        [SerializeField] private string conditionId;

        public string ConditionId => conditionId;

        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            return new Blackbox.Runtime.AI.BehaviourTree.Leaf(
                "Condition",
                BehaviourTreeStrategyRegistry.CreateCondition(
                    conditionId,
                    context));
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Condition nodes cannot have children.";

            return childCount == 0;
        }
    }

    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.decorator",
        "Decorator",
        "Decorators",
        true,
        true,
        0)]
    public class DecoratorNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        public enum DecoratorType {
            Inverter,
            UntilFail
        }

        [SerializeField] private DecoratorType decoratorType;

        public DecoratorType Type => decoratorType;

        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            return decoratorType switch {
                DecoratorType.Inverter =>
                    new Blackbox.Runtime.AI.BehaviourTree.Inverter(
                        "Inverter"),

                DecoratorType.UntilFail =>
                    new Blackbox.Runtime.AI.BehaviourTree.UntilFail(
                        "Until Fail"),

                _ => throw new ArgumentOutOfRangeException()
            };
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 1
                ? null
                : "Decorators must have exactly one child.";

            return childCount == 1;
        }
    }

    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.wait",
        "Wait",
        "Actions",
        true,
        false,
        1)]
    public class WaitNodeSettings :
        AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        [SerializeField] private float duration = 1f;

        public float Duration => duration;

        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            if (duration < 0f)
                throw new InvalidOperationException(
                    "Wait duration cannot be negative.");

            return new Blackbox.Runtime.AI.BehaviourTree.Leaf(
                "Wait",
                new Blackbox.Runtime.AI.BehaviourTree.WaitStrategy(
                    duration));
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Wait nodes cannot have children.";

            return childCount == 0;
        }
    }
}