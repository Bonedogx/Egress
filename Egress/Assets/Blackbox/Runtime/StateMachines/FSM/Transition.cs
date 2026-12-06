namespace Blackbox.Runtime.StateMachines.FSM {
    public class Transition : ITransition {
        #region Public Fields
        public IState To { get; set; }
        public IPredicate Condition { get; set; }
        #endregion
        
        #region Transition Constructor
        public Transition(IState to, IPredicate condition) {
            To = to;
            Condition = condition;
        }
        #endregion
    }
}