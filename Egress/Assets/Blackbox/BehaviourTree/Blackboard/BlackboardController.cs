using Blackbox.Service_Locator;
using UnityEngine;

namespace Blackbox.BehaviourTree.Blackboard {
    public class BlackboardController : MonoBehaviour {
        #region Inspector Fields
        
        [SerializeField] private BlackboardData blackboardData;
        #endregion
        
        #region Private Fields
        private readonly Blackboard blackboard = new Blackboard();
        private readonly Arbiter arbiter = new Arbiter();
        #endregion
        
        #region Unity Lifecycle
        private void Awake() {
            ServiceLocator.Global.Register(this);
            blackboardData.SetValuesOnBlackboard(blackboard);
            blackboard.Debug();
        }
        
       private void Update() {
            // Execute all agreed actions from the current iteration
            foreach (var action in arbiter.BlackboardIteration(blackboard)) {
                action();
            }
        }
        #endregion
        
        #region Public API
        /// <summary>
        /// Allows class to pull the Blackboard from the controller
        /// </summary>
        /// <returns></returns>
        public Blackboard GetBlackboard() => blackboard;
        
        /// <summary>
        /// Allows IExperts to register themselves with this Blackboard Controller
        /// </summary>
        /// <param name="expert">IExpert Interface</param>
        public void RegisterExpert(IExpert expert) => arbiter.RegisterExpert(expert);
        
        /// <summary>
        /// Allows IExperts to Deregister themselves. Used when the Expert is destroyed etc... 
        /// </summary>
        /// <param name="expert"></param>
        public void DeregisterExpert(IExpert expert) => arbiter.DeregisterExpert(expert);
        #endregion
    }
}