namespace Blackbox.Runtime.StateMachines.PDFSM {
    /// <summary>
    /// Holds shared runtime data and dependencies passed into a <see cref="PushDownFiniteStateMachine"/>
    /// and accessible to its states.
    /// </summary>
    /// <remarks>
    /// Currently an empty placeholder struct; add state-shared fields or properties here as needed.
    /// Because <see cref="Context"/> is a value type (<c>struct</c>), mutating a copy returned by value
    /// will not update the machine unless reassigned via <see cref="PushDownFiniteStateMachine.SetContext"/>
    /// or exposed by reference/class.
    /// </remarks>
    public struct Context { }
}