using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    public readonly struct CombatTargetData {
        public ICombatTarget Target { get; }
        public Transform TargetTransform { get; }
        public Transform TargetPoint { get; }

        public Vector3 TargetPosition =>
            TargetTransform != null
                ? TargetTransform.position
                : Vector3.zero;

        public Vector3 AimPosition =>
            TargetPoint != null
                ? TargetPoint.position
                : TargetPosition;

        public CombatTargetData(
            ICombatTarget target,
            Transform targetTransform,
            Transform targetPoint
        ) {
            Target = target;
            TargetTransform = targetTransform;
            TargetPoint = targetPoint != null
                ? targetPoint
                : targetTransform;
        }
    }
}