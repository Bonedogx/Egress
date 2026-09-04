using System;
using System.Collections.Generic;
using Blackbox.Utils.Extensions;
using UnityUtiles;

namespace Blackbox.BehaviourTree.Blackboard {
    public class Arbiter {
        #region Private Fields
        private readonly List<IExpert> experts = new();
        #endregion
        
        #region Public API
        /// <summary>
        /// Registers Expert with the arbiter system
        /// </summary>
        /// <param name="expert">Object you may want to register</param>
        public void RegisterExpert(IExpert expert) {
            Preconditions.CheckNotNull(expert);
            experts.Add(expert);
        }
        
        /// <summary>
        /// Deregisters Expert with the arbiter system
        /// </summary>
        /// <param name="expert">Object you may want to remove from Arbiter system</param>
        public void DeregisterExpert(IExpert expert) {
            Preconditions.CheckNotNull(expert);
            experts.Remove(expert);
        }
        
        /// <summary>
        /// Iterates a blackboard. It will go through each IExpert registered, get their instances of their own blackboards
        /// </summary>
        /// <param name="blackboard"></param>
        /// <returns></returns>
        public List<Action> BlackboardIteration(Blackboard blackboard) {
            IExpert bestExpert = null;
            int highestInsistence = 0;

            foreach (IExpert expert in experts) {
                int insistence = expert.GetInsistence(blackboard);
                if (insistence > highestInsistence) {
                    highestInsistence = insistence;
                    bestExpert = expert;
                }
            }
            
            bestExpert?.Execute(blackboard);
            
            var actions = new List<Action>(blackboard.PassedActions);
            blackboard.ClearActions();
            
            // Return or execute the actions here
            return actions;
        }
        #endregion
    }
}