using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Considerations {
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Considerations/CurveConsideration")]
    public class CurveConsideration : Consideration {
        public AnimationCurve curve;
        public string contextKey;

        public override float Evaluate(AIContext aiContext) {
            float inputValue = aiContext.GetData<float>(contextKey);
            
            float utility = curve.Evaluate(inputValue);
            return Mathf.Clamp01(utility);
        }

        void Reset() {
            curve = new AnimationCurve(
                new Keyframe(0f, 1f), // At normalized distance 0, utility is 1
                new Keyframe(1f, 0f)  // At normalized distance 1, utility is 0
            );
        }
    }
}