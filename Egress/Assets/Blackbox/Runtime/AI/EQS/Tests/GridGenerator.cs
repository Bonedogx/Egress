using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Runtime.AI.EQS.Generators;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Tests {
    [CreateAssetMenu(fileName = "EQS/Generators/Grid", menuName = "Blackbox/EQS/EQSGrid")]
    public class GridGenerator : EQSGeneratorBase {
        #region Inspector Fields
        [Title("Grid Generator")]
        [LabelText("Size of Grid")]
        [SerializeField] private float size = 10f;
        
        [LabelText("Division within the grid")]
        [SerializeField, Range(2, 64)] private int divisions = 10;
        
        [LabelText("Noise")]
        [SerializeField, Range(0f, 1f)] private float noise = 0f;
        #endregion
        
        #region Generation API
        
        public override IReadOnlyList<QueryPoint> Generate(EQSContext context) {
            int count = divisions * divisions;
            var points = new List<QueryPoint>(count);
            float step = 2f * size / divisions;

            for (int i = 0; i < count; i++) {
                int x = i % divisions;
                int z = i / divisions;
                float px = -size + x * step + step * 0.5f;
                float pz = -size + z * step + step * 0.5f;

                if (noise > 0f) {
                    px += (Random.value - 0.5f) * step * noise;
                    pz += (Random.value - 0.5f) * step * noise;
                }

                Vector3 local = new Vector3(px, 0f, pz);
                points.Add(new QueryPoint(context.QuerierPosition + local));
            }

            return points;
        }
        
        #endregion
    }
}