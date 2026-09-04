using Blackbox.RunTime.Systems.UtilityAI;
using UnityEngine;

namespace Blackbox.UtilityAI.Actions {
    [CreateAssetMenu(menuName = "UtilityAI/Actions/IdleAction")]
    public class IdleAIAction : AIAction {
        public override void Execute(AIContext aiContext) {
            aiContext.agent.SetDestination(aiContext.agent.transform.position);
        }
    }
}