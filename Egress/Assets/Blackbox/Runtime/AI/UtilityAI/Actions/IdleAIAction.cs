using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Actions/IdleAction")]
    public class IdleAIAction : AIAction {
        public override void Execute(AIContext aiContext) {
            aiContext.agent.SetDestination(aiContext.agent.transform.position);
        }
    }
}