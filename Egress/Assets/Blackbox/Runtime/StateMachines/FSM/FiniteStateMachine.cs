using System;
using System.Collections.Generic;

namespace Blackbox.Runtime.StateMachines.FSM {
    /// <summary>
    /// Central controller that manages state registration, processes transitions, 
    /// and executes the active state's lifecycle loop.
    /// </summary>
    public class FiniteStateMachine {
        #region Fields
        private StateNode current;
        private Dictionary<Type, StateNode> nodes = new();
        private HashSet<ITransition> anyTransitions = new();
        #endregion
        
        #region Public API
        /// <summary>
        /// Checks for valid transitions and runs the active state's frame-rate Update logic.
        /// </summary>
        public void Update() {
            var transition = GetTransition();
            if (transition != null) {
                ChangeState(transition.To);
            }

            current.State?.Update();
        }
        
        /// <summary>
        /// Runs the active state's physics-rate FixedUpdate logic.
        /// </summary>
        public void FixedUpdate() {
            current.State?.FixedUpdate();
        }
        
        /// <summary>
        /// Sets the entry/initial state of the state machine. 
        /// Must be called before running Update loops.
        /// </summary>
        /// <param name="state">The state to start the machine with.</param>
        public void SetState(IState state) {
            current = nodes[state.GetType()];
            current.State?.OnEnter();
        }
        
        /// <summary>
        /// Adds a global transition that can interrupt the current active state regardless of what it is.
        /// </summary>
        /// <param name="to">The destination state.</param>
        /// <param name="condition">The condition that must pass to trigger the change.</param>
        public void AddAnyTransition(IState to, IPredicate condition) {
            anyTransitions.Add(new Transition(to, condition));
        }
        
        /// <summary>
        /// Adds a targeted transition between two specific states.
        /// </summary>
        /// <param name="from">The originating state.</param>
        /// <param name="to">The destination state.</param>
        /// <param name="condition">The condition required to switch from 'from' to 'to'.</param>
        public void AddTransition(IState from, IState to, IPredicate condition) {
            GetOrAddNode(from).AddTransition(GetOrAddNode(to).State, condition);
        }
        
        /// <summary>
        /// Gets the current active state of the machine.
        /// </summary>
        public IState CurrentState => current?.State;
        #endregion
        
        #region Private API
        private void ChangeState(IState state) {
            if (state == current.State) return;

            var previousState = current.State;
            var nextState = nodes[state.GetType()].State;

            previousState?.OnExit();
            nextState?.OnEnter();

            current = nodes[state.GetType()];
        }

        private ITransition GetTransition() {
            // "Any State" transitions take priority over specific state transitions
            foreach (var transition in anyTransitions) {
                if (transition.Condition.Evaluate()) {
                    return transition;
                }
            }

            foreach (var transition in current.Transitions) {
                if (transition.Condition.Evaluate()) {
                    return transition;
                }
            }

            return null;
        }

        private StateNode GetOrAddNode(IState state) {
            var node = nodes.GetValueOrDefault(state.GetType());

            if (node == null) {
                node = new StateNode(state);
                nodes.Add(state.GetType(), node);
            }

            return node;
        }
        
        /// <summary>
        /// Internal data wrapper that keeps track of an individual state and its outgoing transition collection.
        /// </summary>
        private class StateNode {
            public IState State { get; }
            public HashSet<ITransition> Transitions { get; }

            public StateNode(IState state) {
                State = state;
                Transitions = new HashSet<ITransition>();
            
            }
            public void AddTransition(IState to, IPredicate condition) {
                Transitions.Add(new Transition(to, condition));
            }
        }
        #endregion
    }

}
