using System;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using UnityEngine;
using RuntimeNode = Blackbox.Runtime.AI.BehaviourTree.Node;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.blackboard.bool-set",
        "Set Blackboard Bool",
        "Actions",
        true,
        false,
        2)]
    public sealed class BlackboardBoolSetValueNodeSettings : AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        #region Inspector Fields
        [SerializeField] private string keyName = "TargetVisible";
        [SerializeField] private bool value = true;
        #endregion
        
        #region Public Properties
        public string KeyName => keyName;
        #endregion

        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            if (string.IsNullOrWhiteSpace(keyName)) {
                throw new InvalidOperationException(
                    "Blackboard Set Value requires a key name.");
            }

            var key = context.Blackboard.GetOrRegisterKey(keyName);

            return new Leaf(
                "Set Blackboard Bool",
                new ActionStrategy(() =>
                    context.Blackboard.SetValue(key, value)));
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Blackboard Set Value nodes cannot have children.";

            return childCount == 0;
        }
    }
}