using System.Collections.Generic;
using System.Threading;

namespace Blackbox.Runtime.StateMachines.PDFSM {
    /// <summary>
    /// Manages a stack-based finite state machine where states can be pushed onto or popped off
    /// a LIFO stack while only the top state is actively ticked.
    /// </summary>
    /// <remarks>
    /// Pushing a state suspends the previous top state without exiting it, allowing the machine
    /// to return to prior states once higher-priority or sub-states are popped.
    /// </remarks>
    public class PushDownFiniteStateMachine {
        #region Stack
        
        /// <summary>
        /// Internal LIFO stack of active and suspended states; the top element is the active state.
        /// </summary>
        private readonly Stack<State> _stateStack = new();

        #endregion
        
        #region Public Properties
        
        /// <summary>
        /// Gets the currently active state at the top of the stack, or <c>null</c> if the stack is empty.
        /// </summary>
        public State CurrentState => _stateStack.Count > 0 ? _stateStack.Peek() : null;
        
        /// <summary>
        /// Shared context data associated with this state machine instance.
        /// </summary>
        public Context Context;

        #endregion
        
        #region Constructor
        
        /// <summary>
        /// Initializes a new instance of the <see cref="PushDownFiniteStateMachine"/> class
        /// with the specified initial context.
        /// </summary>
        /// <param name="context">The initial context data for the state machine.</param>
        public PushDownFiniteStateMachine(Context context) {
            Context = context;
        }
        
        #endregion
        
        #region Public Methods
        
        /// <summary>
        /// Pushes a new state onto the top of the stack and invokes its <see cref="State.Enter"/> method.
        /// </summary>
        /// <param name="newState">The state to push and activate.</param>
        public void PushState(State newState) {
            _stateStack.Push(newState);
            newState.Enter();
        }
        
        /// <summary>
        /// Exits and removes the current top state from the stack, if any states are present.
        /// </summary>
        /// <param name="newState">
        /// Optional/target state parameter (currently unused; <see cref="CurrentState"/> is always popped).
        /// </param>
        public void PopState(State newState) {
            if (_stateStack.Count == 0) return;
            
            CurrentState.Exit();
            _stateStack.Pop();
        }
        
        /// <summary>
        /// Advances the currently active state by calling <see cref="State.Tick"/> if a state is present.
        /// </summary>
        public void Update() => CurrentState?.Tick();
        
        /// <summary>
        /// Replaces the state machine's <see cref="Context"/> value.
        /// </summary>
        /// <param name="context">The new context to assign.</param>
        public void SetContext(Context context) => Context = context;

        #endregion
    }
}