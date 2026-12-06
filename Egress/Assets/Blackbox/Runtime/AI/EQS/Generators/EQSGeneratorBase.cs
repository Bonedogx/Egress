using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Generators {
    /// <summary>
    /// Base for asset-based eqs generators. Create assets via CreateAssetMenu and assign to an EnvironmentQuery. 
    /// </summary>
    public abstract class EQSGeneratorBase : ScriptableObject {
        public abstract IReadOnlyList<QueryPoint> Generate(EQSContext context);
    }
}