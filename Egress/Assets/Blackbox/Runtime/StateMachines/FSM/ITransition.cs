namespace Blackbox.Runtime.StateMachines.FSM {
    public interface ITransition {
        IState To { get; }
        IPredicate Condition { get; }
    }
}