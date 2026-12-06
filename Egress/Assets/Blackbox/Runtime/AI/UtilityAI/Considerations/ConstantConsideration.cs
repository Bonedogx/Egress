using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Considerations {
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Considerations/Constant")]
    public class ConstantConsideration : Consideration {
        public float value;
        
        public override float Evaluate(AIContext aiContext) => value;
    }
}