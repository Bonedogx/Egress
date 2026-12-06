using Blackbox.Core.Extensions;
using Blackbox.Runtime.AI.UtilityAI.Brain;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Considerations {
    [CreateAssetMenu(menuName = "Blackbox/UtilityAI/Considerations/InRangeConsideration")]
    public class InRangeConsideration : Consideration {
        public float maxDistance = 10f;
        public float maxAngle = 360f;
        public string targetTag = "Target";
        public AnimationCurve curve;

        public override float Evaluate(AIContext aiContext) {
            if (!aiContext.sensor.targetTags.Contains(targetTag)) {
                aiContext.sensor.targetTags.Add(targetTag);
            }
            
            Transform targetTransform = aiContext.sensor.GetClosestTarget(targetTag);
            if (targetTransform == null) return 0f;
            
            Transform agentTransform = aiContext.agent.transform;
            
            bool isInRange = agentTransform.InRangeOf(targetTransform, maxDistance, maxAngle);
            if (!isInRange) return 0f;
            
            Vector3 directionToTarget = targetTransform.position - agentTransform.position;
            float distanceToTarget = directionToTarget.With(y:0).magnitude;
            
            float normalizedDistance = Mathf.Clamp01(distanceToTarget / maxDistance);
            
            float utility = curve.Evaluate(normalizedDistance);
            return Mathf.Clamp01(utility);
        }
        
        void Reset() {
            curve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f)
            );
        }
    }
}