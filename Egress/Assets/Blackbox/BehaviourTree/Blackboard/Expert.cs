namespace Blackbox.BehaviourTree.Blackboard {
    /// <summary>
    /// Interface that allows Behavior Tree users to register themselves to communicate with the BlackboardController.
    /// </summary>
    public interface IExpert {
        #region Interface Implementation
        int GetInsistence(Blackboard blackboard);
        void Execute(Blackboard blackboard);
        #endregion
    }
}