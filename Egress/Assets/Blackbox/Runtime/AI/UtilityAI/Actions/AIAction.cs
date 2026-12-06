using Blackbox.Core.Attributes;
using Blackbox.Runtime.AI.UtilityAI.Brain;
using Blackbox.Runtime.AI.UtilityAI.Considerations;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    public abstract class AIAction : ScriptableObject {
        #region Public Fields
        [Title("AI Action Base")]
        [LabelText("Target Tag")]
        public string targetTag;
        [LabelText("Consideration")]
        public Consideration consideration;
        #endregion
        
        #region Public API
        public virtual void Initialize(AIContext aiContext) {
            // Optional initialization logic
        }
        
        public float CalculateUtility(AIContext aiContext) => consideration.Evaluate(aiContext);
        
        public abstract void Execute(AIContext aiContext);
        #endregion
    }
}