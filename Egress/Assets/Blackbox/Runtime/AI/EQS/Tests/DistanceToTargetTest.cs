using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Tests {
    [CreateAssetMenu(menuName = "Blackbox/EQS/Test/Distance To Target Test", fileName = "EQS_DistanceToTargetTest")]
    public class DistanceToTargetTest : EQSTestBase {
        #region Inspector Fields
        [Title("Distance To Target Test")]
        [LabelText("Decay Parameter")]
        [Tooltip("Score decays with distance.")]
        [SerializeField, Range(0.5f, 50f)] private float decayParam = 5f; // score decays with distance 
        
        [LabelText("Prefer Father from Distance")]
        [Tooltip("If Ture, The test will perfre points father from the target. Mostly used for an retreat processes.")]
        [SerializeField] private bool preferFar = false; // If true, prefer points father from target (e.g for retreat)
        #endregion
        
        #region EQS Test API | Evaluate
        public override float Evaluate(in QueryPoint point, in EQSContext context) {
            float distance = Vector3.Distance(context.TargetPosition, point.Position);
            float score = Mathf.Exp(-distance / decayParam);
            return preferFar ? 1f - score : score;
        }
        #endregion
    }
}