using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.Graphs;
using Blackbox.Runtime.AI.BehaviourTree;
using UnityEngine;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    /// <summary>
    /// A single state. Each of its three slots (Enter, Update, Exit)
    /// accepts an optional action node built from existing blackboard
    /// node types (Set Value, Wait, Blackboard Condition, ...).
    ///
    /// Actions are executed in the order they appear in the graph from
    /// top to bottom, matching the visual ordering convention used by
    /// the Behavior Tree compiler.
    /// </summary>
    [Serializable]
    [AIGraphNode(
        AIGraphType.StateMachine,
        "sm.state",
        "State",
        "Structure",
        true,
        true,
        0)]
    public sealed class StateNodeSettings : AIGraphNodeSettings, IStateMachineSettingsBuilder {
        #region Inspector Fields

        [Header("State Name")] [SerializeField]
        private string stateName = "NewState";

        #endregion

        #region Public Properties

        public string StateName => string.IsNullOrWhiteSpace(stateName)
            ? "State"
            : stateName;

        #endregion

        #region IStateMachineSettingsBuilder Implementation

        public bool ValidateChildCount(
            int childCount,
            out string error) {
            // Children are the optional Enter/Update/Exit action nodes.
            error = childCount <= 3
                ? null
                : "A state can have at most three child action nodes (Enter, Update, Exit).";

            return childCount <= 3;
        }

        #endregion
    }
}
