using System;
using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    public class CombatDummyTarget : MonoBehaviour, ICombatTarget {
        [SerializeField] private Transform targetPoint;
        [SerializeField] private bool targetable = true;

        public Transform TargetTransform => transform;

        public Transform TargetPoint =>
            targetPoint != null ? targetPoint : transform;

        public bool IsTargetable =>
            targetable && isActiveAndEnabled;

        private void OnEnable() {
            CombatTargetRegistry.Register(this);
        }

        private void OnDisable() {
            CombatTargetRegistry.Unregister(this);
        }

        public bool CanBeTargetedBy(Transform attacker) {
            return IsTargetable;
        }
    }
}