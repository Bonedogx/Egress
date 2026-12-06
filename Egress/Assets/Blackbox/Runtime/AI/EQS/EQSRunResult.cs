using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS {
    public struct EQSRunResult {
        #region Public Fields
        public bool Success;
        public Vector3 BestPosition;
        public float BestScore;
        public int BestIndex;
        public IReadOnlyList<QueryPoint> AllCandidates;
        #endregion
        
        #region Public API
        public static EQSRunResult Failure() {
            return new EQSRunResult {
                Success = false,
                BestPosition = Vector3.zero,
                BestScore = 0f,
                BestIndex = -1,
            };
        }
        #endregion
    }
}