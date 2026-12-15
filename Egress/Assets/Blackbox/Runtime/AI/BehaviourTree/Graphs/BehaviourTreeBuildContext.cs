using System;
using UnityEngine;

namespace Blackbox.Runtime.AI.BehaviourTree.Graphs {
    public sealed class BehaviourTreeBuildContext {
        public GameObject Agent { get; }
        public Transform Transform { get; }
        public Blackboard.Blackboard Blackboard { get; }

        public BehaviourTreeBuildContext(
            GameObject agent,
            Blackboard.Blackboard blackboard) {
            if (agent == null)
                throw new ArgumentNullException(nameof(agent));

            Agent = agent;
            Transform = agent.transform;
            Blackboard = blackboard ??
                         throw new ArgumentNullException(nameof(blackboard));
        }
    }

    public interface IBehaviourTreeGraphNodeBuilder {
        Node CreateRuntimeNode(
            BehaviourTreeBuildContext context);

        bool ValidateChildCount(
            int childCount,
            out string error);
    }
}