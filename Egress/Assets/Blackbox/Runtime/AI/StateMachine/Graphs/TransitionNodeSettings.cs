using System;
using System.Collections.Generic;
using Blackbox.Runtime.AI.Graphs;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using UnityEngine;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    /// <summary>
    /// A transition edge between two states.
    ///
    /// The transition fires when its blackboard condition becomes true
    /// (a condition of Always, or a Blackboard Comparison against a key
    /// on the shared Blackboard). The target state is stored as a node
    /// id reference and validated by the compiler.
    /// </summary>
    [Serializable]
    [AIGraphNode(
        AIGraphType.StateMachine,
        "sm.transition",
        "Transition",
        "Structure",
        true,
        false,
        1)]
    public sealed class TransitionNodeSettings : AIGraphNodeSettings, IStateMachineSettingsBuilder {
        #region Inspector Fields

        [Header("Condition")] [SerializeField]
        private TransitionCondition condition = TransitionCondition.Always;

        [Header("Blackboard Key")] [SerializeField]
        private string keyName = "TargetVisible";

        [SerializeField] private BlackboardComparisonOperator comparisonOperator =
            BlackboardComparisonOperator.Equal;

        [SerializeField] private AnyValue expectedValue = new AnyValue {
            type = AnyValue.ValueType.Bool,
            boolValue = true
        };

        [Header("Target State")] [SerializeField]
        private string targetStateNodeId;

        #endregion

        #region Public Properties

        public TransitionCondition Condition => condition;
        public string KeyName => keyName;
        public BlackboardComparisonOperator ComparisonOperator => comparisonOperator;
        public AnyValue ExpectedValue => expectedValue;
        public string TargetStateNodeId => targetStateNodeId;

        #endregion

        #region Runtime Behaviour

        /// <summary>
        /// Builds the predicate that decides whether this transition fires.
        /// Throws when the configuration is invalid; the compiler catches
        /// these and turns them into compile errors.
        /// </summary>
        public Func<bool> CreateConditionPredicate(
            StateMachineBuildContext context) {
            if (condition == TransitionCondition.Always)
                return () => true;

            if (condition != TransitionCondition.BlackboardComparison)
                throw new InvalidOperationException(
                    $"Unsupported transition condition '{condition}'.");

            if (string.IsNullOrWhiteSpace(keyName))
                throw new InvalidOperationException(
                    "Blackboard transition requires a key name.");

            if (!BlackboardValueComparison.IsOperatorSupported(
                    expectedValue.type,
                    comparisonOperator))
                throw new InvalidOperationException(
                    $"Operator '{comparisonOperator}' is not supported for " +
                    $"blackboard type '{expectedValue.type}'.");

            BlackboardKey key = context.Blackboard.GetOrRegisterKey(keyName);
            AnyValue expected = expectedValue;
            BlackboardComparisonOperator operation = comparisonOperator;

            return () => BlackboardValueComparison.Compare(
                context.Blackboard,
                key,
                expected,
                operation);
        }

        #endregion

        #region IStateMachineSettingsBuilder Implementation

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Transition nodes cannot have children.";

            return childCount == 0;
        }

        #endregion
    }

    public enum TransitionCondition {
        Always,
        BlackboardComparison
    }
}
