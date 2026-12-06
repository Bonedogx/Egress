using System;

namespace Blackbox.Runtime.StateMachines.FSM {
    public class FuncPredicate : IPredicate {
        #region Private Fields
        private readonly Func<bool> func;
        #endregion
        
        #region Func Constructor
        public FuncPredicate(Func<bool> func) {
            this.func = func;
        }
        #endregion
        
        #region Public API
        public bool Evaluate() => func();
        #endregion
    }
}