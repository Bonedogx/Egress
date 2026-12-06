using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Tests {
    [CreateAssetMenu(menuName = "Blackbox/EQS/Tests/Slope", fileName = "EQS_Slope")]
    public class SlopeTest : EQSTestBase {
        #region Inspector Fields
        [Title("Slope Test")]
        
        [LabelText("Maximum Slope Degrees")]
        [SerializeField] [Range(0f, 90f)] [Tooltip("Max allowed slope (degrees from up); steeper = 0 score.")]
        private float maxSlopeDegrees = 45f;

        #endregion
        
        #region EQS Test API | Evaluate
        public override float Evaluate(in QueryPoint point, in EQSContext context) {
            float angle = Vector3.Angle(Vector3.up, point.Normal);
            if (angle > maxSlopeDegrees) return 0f;
            return 1f - angle / maxSlopeDegrees * 0.5f;
        }
        #endregion
    }
}