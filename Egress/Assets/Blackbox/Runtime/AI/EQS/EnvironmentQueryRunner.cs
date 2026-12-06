using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS {
    [AddComponentMenu("Blackbox/EQS/Environment Query Runner")]
    public class EnvironmentQueryRunner : MonoBehaviour {
        
        #region Inspector Fields

        [Title("Environment Query Runner")]
        [LabelText("Query Asset")] [SerializeField]
        private EnvironmentQueryAsset query;

        [LabelText("Target Reference")] [SerializeField]
        private Transform target;

        [LabelText("Draw Gizmos")] [SerializeField]
        private bool drawGizmos = true;

        #endregion

        #region Public Fields

        public bool RunEveryFrame { get; set; } = false;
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

        public void RunQuery() {
            if (query == null) return;
            context = EQSContext.From(transform, target);
            lastResult = query.Run(context);
        }

        public EQSRunResult RunQuery(EnvironmentQueryAsset asset, Transform targetOverride = null) {
            if (asset == null) {
                lastResult = EQSRunResult.Failure();
                return lastResult;
            }

            context = EQSContext.From(transform, targetOverride != null ? targetOverride : target);
            lastResult = asset.Run(context);
            return lastResult;
        }

        public EQSRunResult RunQuery(EnvironmentQueryAsset asset, Vector3 targetPosition) {
            if (asset == null) {
                lastResult = EQSRunResult.Failure();
                return lastResult;
            }

            context = EQSContext.From(transform);
            context.Target = null;
            context.TargetPosition = targetPosition;
            lastResult = asset.Run(context);
            return lastResult;
        }

        #endregion

#if UNITY_EDITOR
        #region Gizmos API

        private const float NormalGizmoLength = 3f;

        private void OnDrawGizmosSelected() {
            if (!drawGizmos || !Application.isPlaying) return;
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