using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Tests {
    [CreateAssetMenu(menuName = "Blackbox/EQS/Tests/Overlap", fileName = "EQS_Overlap")]
    public class OverlapTest : EQSTestBase {
        #region Fields
        [Title("Overlap Test")]
        
        [LabelText("Radius Amount")]
        [SerializeField] [Tooltip("Radius to check for overlaps.")]
        float radius = 0.5f;

        [SerializeField] [Tooltip("Layers to check; if any overlap, score is 0.")]
        LayerMask rejectLayers;

        #endregion

        public override float Evaluate(in QueryPoint point, in EQSContext context) =>
            Physics.CheckSphere(point.Position, radius, rejectLayers) ? 0f : 1f;
    }
}