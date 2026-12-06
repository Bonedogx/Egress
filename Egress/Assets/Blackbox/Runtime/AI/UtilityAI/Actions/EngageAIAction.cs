using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    /// <summary>
    /// Actively perceiving a target above the alert threshold - chase/attack it.
    /// Re-reads the live target Transform every frame so the Behavior Tree always
    /// has an up-to-date destination while this goal is active.
    ///
    /// Pair with a Consideration that scores high only when PerceptionScoreNormalized
    /// is elevated AND IsPerceivingTarget is true (e.g. a CompositeConsideration
    /// multiplying a CurveConsideration with a BoolContextConsideration).
    /// </summary>

    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Actions/EngageAction")]
    public class EngageAIAction : AIAction {
        public override void Execute(AIContext aiContext) {
            var target = aiContext.GetData<Transform>("PerceptionTarget");
            aiContext.SetData("Goal", EnemyGoal.Engage);
            aiContext.SetData("MoveTarget", target);
            aiContext.SetData("MovePosition", target != null
                ? target.position
                : aiContext.GetData<Vector3>("PerceptionLastKnownPos"));
            aiContext.target = target;
        }
    }
}