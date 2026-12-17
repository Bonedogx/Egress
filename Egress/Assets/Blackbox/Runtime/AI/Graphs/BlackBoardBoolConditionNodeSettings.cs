using System;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using UnityEngine;
using RuntimeNode = Blackbox.Runtime.AI.BehaviourTree.Node;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    [AIGraphNode(AIGraphType.BehaviourTree,
        "bt.blackboard.bool-condition",
        "Blackboard Bool Condition",
        "Conditions",
        true,
        false,
        1)]
    public sealed class BlackboardBoolConditionNodeSettings : AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        #region Inspector Fields
        [SerializeField] private string keyName = "TargetVisible";
        [SerializeField] private bool expectedValue = true;
        #endregion
        
        #region Public Properties
        public string KeyName => keyName;
        #endregion
        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            if (string.IsNullOrWhiteSpace(keyName)) {
                throw new InvalidOperationException(
                    "Blackboard condition requires a key name.");
            }

            var key = context.Blackboard.GetOrRegisterKey(keyName);

            return new Leaf("Blackboard Bool Condition",
                new Condition(() =>
                    context.Blackboard.TryGetValue<bool>(
                        key,
                        out bool currentValue)
                    && currentValue == expectedValue));
        }

        public bool ValidateChildCount(int childCount, out string error) {
            error = childCount == 0
                ? null
                : "Blackboard condition nodes cannot have children.";

            return childCount == 0;
        }
    }
}