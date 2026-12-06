using System.Collections.Generic;

namespace Blackbox.Runtime.AI.EQS {
    /// <summary>
    /// Runs an EnvironmentQueryAsst: Generates candidates, applies tests, and returns the best result. 
    /// </summary>
    public class EQSExecutor {
        /// <summary>
        /// Excute the query and return the best scoring point if any. 
        /// </summary>
        /// <param name="query"></param>
        /// <param name="context"></param>
        /// <returns></returns>
        public static EQSRunResult Run(EnvironmentQueryAsset query, EQSContext context) {
            if (query == null || query.Generator == null) return EQSRunResult.Failure();
            context.Refresh();
            
            IReadOnlyList<QueryPoint> candidates = query.Generator.Generate(context);
            if(candidates == null || candidates.Count == 0) return EQSRunResult.Failure();

            var tests = query.Tests;
            int bestIndex = -1;
            float bestScore = 0f;
            var scored = new List<QueryPoint>(candidates.Count);

            for (int i = 0; i < candidates.Count; i++) {
                QueryPoint qp = candidates[i];
                if (!qp.Valid) continue;
                float score = 1f;

                if (tests != null) {
                    for (int j = 0; j < tests.Count; j++) {
                        score *= tests[j].Evaluate(in qp, in context);
                        if (score <= 0f) break;
                    }
                }

                qp.Score = score;
                scored.Add(qp);

                if (score > bestScore) {
                    bestScore = score;
                    bestIndex = scored.Count - 1;
                    
                }
            }
            
            QueryPoint best = bestIndex >= 0 ? scored[bestIndex] : default;
            return new EQSRunResult {
                Success = bestIndex >= 0,
                BestPosition = bestIndex >= 0 ? best.Position : default,
                BestScore = bestScore >= 0 ? best.Score : 0f,
                BestIndex = bestIndex,
                AllCandidates = scored
            };
        }
    }
}