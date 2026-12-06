using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Generators {
    [CreateAssetMenu(menuName = "Blackbox/EQS/Generators/Circle (FIB)", fileName = "EQS_CircleGenerator")]
    public class CircleGenerator : EQSGeneratorBase {
        #region Inspector Fields
        [Title("Circle Generator Settings")]
        [LabelText("Radius")]
        [SerializeField, Tooltip("Radius of the circle around the agent")]
        private float radius = 10f;
        
        [LabelText("Point Count")]
        [SerializeField, Range(4, 256), Tooltip("Number of points, Fibonacci disc that gives even distribution.")]
        private int pointCount = 32;
        #endregion
        
        #region Public API
        public override IReadOnlyList<QueryPoint> Generate(EQSContext context) {
            var points = new List<QueryPoint>(pointCount);
            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));

            for (int i = 0; i < pointCount; i++) {
                float r = radius * Mathf.Sqrt((i + 0.5f) / pointCount);
                float theta = i * goldenAngle;
                float x = r * Mathf.Cos(theta);
                float z  = r * Mathf.Sin(theta);
                Vector3 local = new Vector3(x, 0f, z);
                Vector3 world = context.QuerierPosition + local;
                points.Add(new QueryPoint(world));
            }

            return points;
        }
        #endregion
    }
}