using Blackbox.Runtime.AI.UtilityAI.Brain;

namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    /// <summary>
    /// Default/fallback goal: declares intent only. The actual patrol movement is
    /// performed by Strategies.PatrolStrategy in the Behaviour Tree, which already
    /// owns its own patrol-point index and Reset() logic - no need to duplicate
    /// that state here.
    ///
    /// Pair with a low ConstantConsideration (e.g. 0.15) so Patrol wins whenever
    /// Engage/Investigate are both gated to zero.
    /// </summary>
    [UnityEngine.CreateAssetMenu(menuName = "Blackbox/UtilityAI/Actions/PatrolAction")]
    public class PatrolAIAction : AIAction {
        public override void Execute(AIContext aiContext) {
            aiContext.SetData("Goal", EnemyGoal.Patrol);
        }
    }
}