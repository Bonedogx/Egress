using System;
using System.Collections.Generic;
using Blackbox.Core.Logger;
using Blackbox.Runtime.AI.BehaviourTree;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    /// <summary>
    /// Wraps any runtime Node (e.g. a Behavior Tree Leaf produced by an
    /// existing node builder) so it can run as a state action strategy.
    /// </summary>
    public sealed class NodeStrategy : IStrategy {
        private readonly Node node;

        public NodeStrategy(Node node) {
            this.node = node ?? throw new ArgumentNullException(nameof(node));
        }

        public Node.Status Process() => node.Process();

        public void Reset() => node.Reset();
    }

    /// <summary>
    /// A compiled state: optional Enter, Update and Exit action lists.
    /// </summary>
    public sealed class StateRuntime {
        public string Id { get; }
        public string Name { get; }

        public IReadOnlyList<IStrategy> EnterActions { get; }
        public IReadOnlyList<IStrategy> UpdateActions { get; }
        public IReadOnlyList<IStrategy> ExitActions { get; }

        public StateRuntime(
            string id,
            string name,
            List<IStrategy> enterActions,
            List<IStrategy> updateActions,
            List<IStrategy> exitActions) {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            EnterActions = enterActions ?? new List<IStrategy>();
            UpdateActions = updateActions ?? new List<IStrategy>();
            ExitActions = exitActions ?? new List<IStrategy>();
        }
    }

    /// <summary>
    /// A compiled transition. SourceIndex -1 means the transition is
    /// evaluated from every state.
    /// </summary>
    public sealed class StateTransition {
        public int SourceIndex { get; }
        public int TargetIndex { get; }
        public Func<bool> Condition { get; }

        public StateTransition(
            int sourceIndex,
            int targetIndex,
            Func<bool> condition) {
            SourceIndex = sourceIndex;
            TargetIndex = targetIndex;
            Condition = condition ?? throw new ArgumentNullException(nameof(condition));
        }

        /// <summary>
        /// True when this transition may be evaluated while
        /// <paramref name="stateIndex"/> is the current state.
        /// </summary>
        public bool CanFireFrom(int stateIndex) =>
            SourceIndex == -1 || SourceIndex == stateIndex;
    }

    /// <summary>
    /// A compiled, executable state machine. Created by
    /// <see cref="StateMachineGraphCompiler"/> and ticked by
    /// <see cref="StateMachineAgent"/>.
    /// </summary>
    public sealed class StateMachineRuntime {
        private readonly List<StateRuntime> states;
        private readonly List<StateTransition> transitions;

        public int CurrentIndex { get; private set; }
        public StateRuntime CurrentState => states[CurrentIndex];

        public StateMachineRuntime(
            List<StateRuntime> states,
            List<StateTransition> transitions,
            int initialIndex) {
            this.states = states ?? throw new ArgumentNullException(nameof(states));
            this.transitions = transitions ?? new List<StateTransition>();

            if (states.Count == 0)
                throw new ArgumentException(
                    "A state machine needs at least one state.",
                    nameof(states));

            if (initialIndex < 0 || initialIndex >= states.Count)
                throw new ArgumentOutOfRangeException(
                    nameof(initialIndex),
                    "Initial state index is out of range.");

            CurrentIndex = initialIndex;
        }

        /// <summary>
        /// Runs the current state's Update actions, then evaluates
        /// outgoing transitions. Source-qualified transitions are
        /// preferred; global transitions (source index -1) are only
        /// considered when no qualified transition fires. Returns true
        /// when a transition fired during this tick.
        /// </summary>
        public bool Tick() {
            RunActions(CurrentState.UpdateActions);

            // Pass 1: transitions whose source is the current state.
            for (int i = 0; i < transitions.Count; i++) {
                StateTransition transition = transitions[i];

                if (transition.SourceIndex != CurrentIndex)
                    continue;

                if (!transition.Condition())
                    continue;

                TransitionTo(transition.TargetIndex);
                return true;
            }

            // Pass 2: global transitions.
            for (int i = 0; i < transitions.Count; i++) {
                StateTransition transition = transitions[i];

                if (transition.SourceIndex != -1)
                    continue;

                if (!transition.Condition())
                    continue;

                TransitionTo(transition.TargetIndex);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Leaves the current state (running its Exit actions) and
        /// enters the target state (running its Enter actions).
        /// </summary>
        public void TransitionTo(int targetIndex) {
            if (targetIndex < 0 || targetIndex >= states.Count)
                throw new ArgumentOutOfRangeException(
                    nameof(targetIndex),
                    "Target state index is out of range.");

            if (targetIndex == CurrentIndex)
                return;

            RunActions(CurrentState.ExitActions);

            CurrentIndex = targetIndex;

            RunActions(CurrentState.EnterActions);
        }

        /// <summary>
        /// Enters the initial state without running Exit actions
        /// (there is no current state yet).
        /// </summary>
        public void Start() {
            RunActions(CurrentState.EnterActions);
        }

        private static void RunActions(IReadOnlyList<IStrategy> actions) {
            if (actions == null)
                return;

            for (int i = 0; i < actions.Count; i++) {
                actions[i].Process();
            }
        }
    }
}
