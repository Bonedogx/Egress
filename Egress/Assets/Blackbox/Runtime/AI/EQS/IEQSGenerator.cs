using System.Collections.Generic;

namespace Blackbox.Runtime.AI.EQS {
    /// <summary>
        /// Produces candidate points for an environment query, implemented as ScriptableObject for asset-based queries.
    /// </summary>
    public interface IEQSGenerator {
        IReadOnlyList<QueryPoint> Generate(EQSContext context);
    }
}