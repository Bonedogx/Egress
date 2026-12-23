using System;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using UnityEngine;
using UnityEngine.AI;
using RuntimeNode = Blackbox.Runtime.AI.BehaviourTree.Node;

namespace Blackbox.Runtime.AI.Graphs {
    /// <summary>
    /// Moves the agent toward the last known position stored on the Blackboard.
    ///
    /// The node reads a <see cref="Vector3"/> from the configured Blackboard key
    /// (default "InvestigatePosition") and composes the existing
    /// <see cref="MoveToPositionStrategy"/> to travel there. A missing key, or a
    /// key holding <see cref="Vector3.zero"/>, produces
    /// <see cref="Node.Status.Failure"/>, so a parent Selector can fall through
    /// to another behaviour.
    ///
    /// Requires a <see cref="NavMeshAgent"/> on the agent GameObject. The
    /// requirement is checked when the graph is compiled, so the error surfaces
    /// as a compile error instead of a silent runtime failure.
    /// </summary>
    [Serializable]
    [AIGraphNode(
        AIGraphType.BehaviourTree,
        "bt.investigate",
        "Investigate",
        "Actions",
        true,
        false,
        3)]
    public sealed class InvestigateNodeSettings : AIGraphNodeSettings, IBehaviourTreeGraphNodeBuilder {
        #region Inspector Fields
        [Header("Blackboard")] [SerializeField]
        private string positionKeyName = "InvestigatePosition";

        [Header("Movement")] [SerializeField]
        private float stoppingDistance = 0.5f;
        #endregion

        #region Public Properties
        public string PositionKeyName => positionKeyName;
        public float StoppingDistance => stoppingDistance;
        #endregion

        #region IBehaviourTreeGraphNodeBuilder Implementation
        public RuntimeNode CreateRuntimeNode(
            BehaviourTreeBuildContext context) {
            if (string.IsNullOrWhiteSpace(positionKeyName))
                throw new InvalidOperationException(
                    "Investigate node requires a Blackboard key name.");

            NavMeshAgent agent = context.Agent.GetComponent<NavMeshAgent>();

            if (agent == null)
                throw new InvalidOperationException(
                    $"Investigate node requires a NavMeshAgent on '{context.Agent.name}'.");

            BlackboardKey key = context.Blackboard.GetOrRegisterKey(positionKeyName);

            return new Leaf("Investigate", new MoveToPositionStrategy(
                agent,
                context.Transform,
                () => context.Blackboard.TryGetValue(key, out Vector3 position)
                    ? position
                    : Vector3.zero,
                stoppingDistance));
        }

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            error = childCount == 0
                ? null
                : "Investigate nodes cannot have children.";

            return childCount == 0;
        }
        #endregion
    }
}
