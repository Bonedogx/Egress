using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Considerations {
    /// <summary>
    /// Reads a bool out of Context.data and returns 1 or 0.
    ///
    /// Intended to be combined inside a CompositeConsideration (operation = Multiply,
    /// allMustBeNonZero = true) alongside a CurveConsideration, e.g.:
    ///
    ///   EngageConsideration     = CurveConsideration("PerceptionScoreNormalized") * BoolContextConsideration("IsPerceivingTarget")
    ///   InvestigateConsideration = CurveConsideration("PerceptionScoreNormalized") * BoolContextConsideration("IsPerceivingTarget", invert: true)
    ///
    /// so Engage only scores while actively perceiving the target, and Investigate
    /// only scores while there's residual perception score but contact has been lost.
    /// </summary>
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Considerations/BoolContextConsideration")]
    public class BoolContextConsideration : Consideration {
        #region Inspector
        public string contextKey;
        public bool invert;
        #endregion
        
        #region Public API
        public override float Evaluate(AIContext aiContext) {
            bool value = aiContext.GetData<bool>(contextKey);
            if (invert) value = !value;
            return value ? 1f : 0f;
        }
        #endregion
    }
}