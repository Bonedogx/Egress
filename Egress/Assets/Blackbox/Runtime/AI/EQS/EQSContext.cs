using UnityEngine;

namespace Blackbox.Runtime.AI.EQS {
    public struct EQSContext {
        #region Public Fields
        public Vector3 QuerierPosition;
        public Transform QuerierTransform;
        public Vector3 TargetPosition;
        public Transform Target;
        #endregion
        
        #region Public API
        public static EQSContext From(Transform querier, Transform target = null) {
            EQSContext ctx = new EQSContext {
                QuerierTransform = querier,
                QuerierPosition = querier != null ? querier.position : Vector3.zero,
                Target = target,
                TargetPosition = target != null ? target.position : Vector3.zero
            };
            return ctx;
        }

        public void Refresh() {
            if(QuerierTransform != null) QuerierPosition = QuerierTransform.position;
            if(Target != null) TargetPosition = Target.position;
        }
        #endregion
    }
}