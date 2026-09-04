using Blackbox.Attributes;
using UnityEngine;

namespace Blackbox.EQS {
    /// <summary>
    /// Component that runs EQS each frame or on demand and exposes the base results.
    /// Assign a query asset, set querier (this transform) and optional target; read BestPosition / LastResult.
    /// </summary>
    public class EnvironmentQueryRunner : MonoBehaviour {
        #region Inspector Fields

        [Title("Environment Query Runner")] [LabelText("Query Asset")] [SerializeField]
        private EnvironmentQueryAsset query;

        [LabelText("Target Reference")] [SerializeField]
        private Transform target;

        [LabelText("Draw Gizmos")] [SerializeField]
        private bool drawGizmos = true;

        #endregion

        #region Public Fields

        public bool RunEveryFrame { get; set; } = true;
        public EnvironmentQueryAsset Query => query;
        public EQSRunResult LastResult => lastResult;

        #endregion

        #region Private Fields

        private EQSContext context;
        private EQSRunResult lastResult;

        #endregion

        #region Unity Lifecycle

        private protected void Start() {
            if (query != null) {
                RunEveryFrame = query.AgentStrategy == EqsAgentStrategy.Continuous && !query.RunOnce;
                if (!RunEveryFrame) RunQuery();
            }
        }

        private protected void Update() {
            if (RunEveryFrame && query != null) RunQuery();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Run the assigned query once and store the result in LastResult.
        /// </summary>
        public void RunQuery() {
            if (query == null) return;
            context = EQSContext.From(transform, target);
            lastResult = query.Run(context);
        }


        /// <summary>
        /// Run a specific query with optional target override.
        /// </summary>
        public EQSRunResult RunQuery(EnvironmentQueryAsset asset, Transform targetOverride = null) {
            EQSContext ctx = EQSContext.From(transform, targetOverride != null ? targetOverride : target);
            return asset != null ? asset.Run(ctx) : EQSRunResult.Failure();
        }

        #endregion

#if UNITY_EDITOR
        #region Gizmos API
        private const float NormalGizmoLength = 3f;

        private void OnDrawGizmosSelected() {
            if (!drawGizmos || !Application.isPlaying || query == null) return;
            if (lastResult.AllCandidates == null) return;

            for (int i = 0; i < lastResult.AllCandidates.Count; i++) {
                QueryPoint p = lastResult.AllCandidates[i];

                if (lastResult.Success && i == lastResult.BestIndex) {
                    Gizmos.color = Color.green;
                    Gizmos.DrawWireSphere(p.Position, 0.5f);
                }
                else {
                    Gizmos.color = p.Score < 0.05f ? Color.red : Color.blue;
                    Gizmos.DrawWireSphere(p.Position, 0.2f);
                }

                Gizmos.DrawLine(p.Position, p.Position + p.Normal * NormalGizmoLength);
            }
        }
        #endregion
#endif
    }
}
