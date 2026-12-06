namespace Blackbox.Runtime.StateMachines.FSM {
    /// <summary>
    /// Defines the lifecycle methods for a state within the Finite State Machine
    /// </summary>
    public interface IState {
        void OnEnter(); //Triggered immediately when entering a state. Used for initialization/setup. 
        void OnExit(); //Triggered immediately before transitioning away to another state. Used for clean up
        void Update();
        void FixedUpdate();
    }
}