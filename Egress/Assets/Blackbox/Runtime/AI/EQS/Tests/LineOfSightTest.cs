using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Tests {
    [CreateAssetMenu(menuName = "Blackbox/EQS/Tests/Line Of Sight", fileName = "EQS_LineOfSight")]
    public class LineOfSightTest : EQSTestBase {
        #region Fields
        [Title("Line Of Sight Test")]
        
        [LabelText("Block Layers")]
        [SerializeField] [Tooltip("Layers that block line of sight.")]
        private LayerMask blockLayers;
        
        [LabelText("Require Loss of Sight")]
        [SerializeField] [Tooltip("If false, points WITH line of sight get 0 (e.g. for cover processes).")]
        private bool requireLos = true;
        
        [LabelText("Points from Target")]
        [SerializeField] [Tooltip("If true, check from candidate point to target; else from querier to target.")]
        private bool fromPointToTarget = false;

        #endregion
        
        #region EQS Test API | Evaluate
        public override float Evaluate(in QueryPoint point, in EQSContext context) {
            Vector3 origin = fromPointToTarget ? point.Position : context.QuerierPosition;
            Vector3 toTarget = context.TargetPosition - origin;
            float dist = toTarget.magnitude;
            if (dist < 0.001f) return 1f;
            bool hasLos = !Physics.Raycast(origin, toTarget.normalized, dist, blockLayers);
            bool pass = requireLos ? hasLos : !hasLos;
            return pass ? 1f : 0f;
        }
        #endregion
        
    }
}