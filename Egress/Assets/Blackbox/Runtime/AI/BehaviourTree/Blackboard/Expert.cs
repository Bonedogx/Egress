namespace Blackbox.Runtime.AI.BehaviourTree.Blackboard {
    /// <summary>
    /// Interface that allows Behavior Tree users to register themselves to communicate with the BlackboardController.
    /// </summary>
    public interface IExpert {
        #region Interface Implementation
        int GetInsistence(Runtime.AI.BehaviourTree.Blackboard.Blackboard blackboard);
        void Execute(Runtime.AI.BehaviourTree.Blackboard.Blackboard blackboard);
        #endregion
    }
}