namespace Blackbox.Runtime.StateMachines.PDFSM {
    /// <summary>
    /// Base class for states executed within a <see cref="PushDownFiniteStateMachine"/>.
    /// </summary>
    public abstract class State {
        #region Private Fields
        
        /// <summary>
        /// Reference to the owning <see cref="PushDownFiniteStateMachine"/> instance.
        /// </summary>
        private protected readonly PushDownFiniteStateMachine machine;
        
        #endregion
        
        #region Constructor
        
        /// <summary>
        /// Initializes a new state bound to the specified state machine.
        /// </summary>
        /// <param name="machine">The <see cref="PushDownFiniteStateMachine"/> that owns this state.</param>
        protected State(PushDownFiniteStateMachine machine) {
            this.machine = machine;
        }
        
        #endregion
        
        #region Abstract API
        
        /// <summary>
        /// Called when this state is pushed onto the state machine stack and becomes active.
        /// </summary>
        public abstract void Enter();
        
        /// <summary>
        /// Called immediately before this state is popped off the state machine stack.
        /// </summary>
        public abstract void Exit();
        
        /// <summary>
        /// Called each frame or update step while this state is at the top of the stack.
        /// </summary>
        public abstract void Tick();
        
        
        #endregion
    }
}