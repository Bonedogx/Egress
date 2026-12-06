using System.Collections.Generic;
using Blackbox.Runtime.AI.UtilityAI.Actions;
using Blackbox.Runtime.Gameplay.Health;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Brain {
    [DefaultExecutionOrder(100)]
    public class Brain : MonoBehaviour {
        #region Inspector
        public List<AIAction> actions;
        public AIContext aiContext;

        public HealthComponent health;
        #endregion
        
        #region Unity Lifecycle
        private void Awake() {
            aiContext = new AIContext(this);
            health = GetComponent<HealthComponent>();

            foreach (var action in actions) {
                action.Initialize(aiContext);
            }
        }

        private void LateUpdate() {
            UpdateContext();
            
            AIAction bestAction = null;
            float highestUtility = float.MinValue;

            foreach (var action in actions) {
                float utility = action.CalculateUtility(aiContext);
                if (utility > highestUtility) {
                    highestUtility = utility;
                    bestAction = action;
                }
            }

            if (bestAction != null) {
                bestAction.Execute(aiContext);
            }
        }
        
        #endregion
        
        #region Private API
        private void UpdateContext() {
            aiContext.SetData("health", health.normalizedHealth);
        }
        #endregion
    }
}