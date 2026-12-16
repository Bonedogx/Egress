using System;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using UnityEngine;
using RuntimeNode = Blackbox.Runtime.AI.BehaviourTree.Node;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.blackboard.condition",
        "Blackboard Condition",
        "Conditions",
        true,
        false,
        1)]
    
    public sealed class BlackboardConditionNodeSettings : AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        #region Inspector Fields

        [Header("Blackboard Key")] [SerializeField]
        private string keyName = "TargetDistance";

        [Header("Comparison")] [SerializeField]
        private BlackboardComparisonOperator comparisonOperator = BlackboardComparisonOperator.LessThan;

        [SerializeField] private AnyValue expectedValue = new AnyValue {
            type = AnyValue.ValueType.Float,
            floatValue = 5f
        };

        #endregion

        #region Public Fields & Properties

        public string KeyName => keyName;
        public AnyValue ExpectedValue => expectedValue;
        public BlackboardComparisonOperator ComparisonOperator => comparisonOperator;

        #endregion

        #region IBehaviourTreeGraphNodeBuilder Implementation

        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            if (string.IsNullOrWhiteSpace(keyName)) {
                throw new InvalidOperationException("Blackboard Condition requires a key name.");
            }

            if (!BlackboardValueComparison.IsOperatorSupported(expectedValue.type, comparisonOperator)) {
                throw new InvalidOperationException(
                    $"Operator '{comparisonOperator}' is not supported " +
                    $"for Blackboard type '{expectedValue.type}'.");
            }

            BlackboardKey key = context.Blackboard.GetOrRegisterKey(keyName);

            AnyValue expected = expectedValue;

            BlackboardComparisonOperator operation = comparisonOperator;

            return new Leaf("Blackboard Condition", 
                new Condition(() => BlackboardValueComparison.Compare(context.Blackboard, key, expected, operation)));
            
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Blackboard Condition nodes cannot have children.";

            return childCount == 0;
        }

        #endregion
    }
}