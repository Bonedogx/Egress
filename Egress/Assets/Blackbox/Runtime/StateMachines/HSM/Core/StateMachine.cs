using System.Collections.Generic;

namespace Blackbox.Runtime.StateMachines.HSM.Core {
    public class StateMachine {
        #region Public Fields
        public readonly State Root;
        public readonly TransitionSequencer Sequencer;
        #endregion
        
        #region Private Fields
        private bool started;
        #endregion
        
        #region StateMachine Constructor
        public StateMachine(State root) {
            Root = root;
            Sequencer = new TransitionSequencer(this);
        }
        #endregion
        
        #region State Machine Lifecycle API
        public void Start() {
            if (started) return;
            
            started = true;
            Root.Enter();
        }

        public void Tick(float deltaTime) {
            if (!started) Start();
            Sequencer.Tick(deltaTime);
        }
        
        internal void InternalTick(float deltaTime) => Root.Update(deltaTime);
        #endregion 
        
        #region Public API
        // Perform the actual switch from 'from' to 'to' by exiting up to the shared ancestor, then entering down to the target.
        public void ChangeState(State from, State to) {
            if (from == to || from == null || to == null) return;
            
            State lca = TransitionSequencer.Lca(from, to);
            
            // Exit current branch up to (but not including) LCA
            for (State s = from; s != lca; s = s.Parent) s.Exit();
            
            // Enter target branch from LCA down to target
            var stack = new Stack<State>();
            for (State s = to; s != lca; s = s.Parent) stack.Push(s);
            while (stack.Count > 0) stack.Pop().Enter();
        }
        #endregion
    }
}