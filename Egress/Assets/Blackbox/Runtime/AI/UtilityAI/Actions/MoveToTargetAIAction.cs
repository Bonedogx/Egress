using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Actions {
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Actions/MoveToTargetAction")]
    public class MoveToTargetAIAction : AIAction {
        public override void Initialize(AIContext aiContext) {
            aiContext.sensor.targetTags.Add(targetTag);
        }

        public override void Execute(AIContext aiContext) {
            var target = aiContext.sensor.GetClosestTarget(targetTag);
            if (target == null) return;

            aiContext.target = target;
            
            aiContext.agent.SetDestination(target.position);
        }
    }
}