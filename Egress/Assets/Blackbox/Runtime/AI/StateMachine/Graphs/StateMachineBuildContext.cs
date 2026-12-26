using System;
using UnityEngine;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    /// <summary>
    /// Everything a state-machine node builder needs at compile time:
    /// the agent GameObject, its Transform, and the Blackboard the
    /// machine reads and writes at runtime.
    /// </summary>
    public sealed class StateMachineBuildContext {
        public GameObject Agent { get; }
        public Transform Transform { get; }
        public Blackboard Blackboard { get; }

        public StateMachineBuildContext(
            GameObject agent,
            Blackboard blackboard) {
            if (agent == null)
                throw new ArgumentNullException(nameof(agent));

            Agent = agent;
            Transform = agent.transform;
            Blackboard = blackboard ??
                         throw new ArgumentNullException(nameof(blackboard));
        }
    }

    /// <summary>
    /// Implemented by state-machine node settings classes that can
    /// produce runtime behaviour during compilation.
    /// </summary>
    public interface IStateMachineSettingsBuilder {
        bool ValidateChildCount(
            int childCount,
            out string error);
    }

    /// <summary>
    /// Optional marker for builders that also produce a runtime strategy
    /// (used by state action nodes on Enter/Update/Exit slots).
    /// </summary>
    public interface IStateActionBuilder : IStateMachineSettingsBuilder {
        BehaviourTree.IStrategy CreateStrategy(
            StateMachineBuildContext context);
    }
}
