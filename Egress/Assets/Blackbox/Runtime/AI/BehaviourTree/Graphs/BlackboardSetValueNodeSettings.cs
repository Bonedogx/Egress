using System;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using Blackbox.Runtime.AI.Graphs;
using UnityEngine;
using RuntimeNode = Blackbox.Runtime.AI.BehaviourTree.Node;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    [AIGraphNode(AIGraphType.BehaviourTree, "bt.blackboard.set-value", 
        "Set Blackboard Value", "Actions",
        true, false, 2)]
    public sealed class BlackboardSetValueNodeSettings : AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        #region Insepctor Fields
        [Header("Blackboard Key")] 
        [SerializeField] private string keyName = "TargetVisible";

        [Header("Value")] 
        [SerializeField] private AnyValue assignedValue = new AnyValue {
            type = AnyValue.ValueType.Bool,
            boolValue = true
        };
        
        #endregion
        
        #region Public Fields & Properties
        
        public string KeyName => keyName;
        public AnyValue AssignedValue => assignedValue;
        
        #endregion
        
        #region IBehaviourTreeGraphNodeBuilder Implementation
        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            if (string.IsNullOrWhiteSpace(keyName)) {
                throw new InvalidOperationException(
                    "Set Blackboard Value requires a key name.");
            }

            BlackboardKey key = context.Blackboard.GetOrRegisterKey(keyName);

            // Capture a copy of the serialized value.
            AnyValue value = assignedValue;

            return new Leaf("Set Blackboard Value",
                new ActionStrategy(() => SetValue(context.Blackboard, key, value)));
        }

        private static void SetValue(Blackboard blackboard, BlackboardKey key, AnyValue value) {
            switch (value.type) {
                case AnyValue.ValueType.Bool:
                    blackboard.SetValue<bool>(
                        key,
                        value.boolValue);
                    break;

                case AnyValue.ValueType.Int:
                    blackboard.SetValue<int>(
                        key,
                        value.intValue);
                    break;

                case AnyValue.ValueType.Float:
                    blackboard.SetValue<float>(
                        key,
                        value.floatValue);
                    break;

                case AnyValue.ValueType.String:
                    blackboard.SetValue<string>(
                        key,
                        value.stringValue);
                    break;

                case AnyValue.ValueType.Vector3:
                    blackboard.SetValue<Vector3>(
                        key,
                        value.vector3Value);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(value.type),
                        value.type,
                        "Unsupported Blackboard value type.");
            }
        }

        public bool ValidateChildCount(int childCount, out string error) {
            error = childCount == 
                    0 ? null : "Set Blackboard Value nodes cannot have children.";

            return childCount == 0;
        }
        #endregion
    }
}