using Blackbox.RunTime.Systems.UtilityAI;
using UnityEngine;

namespace Blackbox.UtilityAI.Considerations {
    [CreateAssetMenu(menuName = "UtilityAI/Considerations/Constant")]
    public class ConstantConsideration : Consideration {
        public float value;
        
        public override float Evaluate(AIContext aiContext) => value;
    }
}