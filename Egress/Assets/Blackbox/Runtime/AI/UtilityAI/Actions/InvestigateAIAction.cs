using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    /// <summary>
    /// "Something is/was here, go check it out." Targets the last known position of
    /// the perceived track rather than a live Transform, since by the time this action
    /// is selected (residual score, no longer actively perceiving) the agent has lost
    /// direct sight/sound of the target.
    ///
    /// Pair with a Consideration that scores high only when PerceptionScoreNormalized
    /// is elevated AND IsPerceivingTarget is false (e.g. a CompositeConsideration
    /// multiplying a CurveConsideration with a BoolContextConsideration(invert: true)).
    /// </summary>
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Actions/InvestigateAction")]
    public class InvestigateAIAction : AIAction {
        public override void Execute(AIContext aiContext) {
            aiContext.SetData("Goal", EnemyGoal.Investigate);
            aiContext.SetData("MovePosition", aiContext.GetData<Vector3>("PerceptionLastKnownPos"));
        }
    }
}