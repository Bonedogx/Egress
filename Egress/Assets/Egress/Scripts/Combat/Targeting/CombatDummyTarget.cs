using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    public class CombatDummyTarget : MonoBehaviour, ICombatTarget {
        #region Inspector Fields

        [Header("Target")]
        [SerializeField] private Transform targetPoint;
        [SerializeField] private bool isTargetable = true;

        #endregion

        #region Properties

        public Transform TargetTransform => transform;

        public Transform TargetPoint => targetPoint != null ? targetPoint : transform;

        public bool IsTargetable =>
            isTargetable && isActiveAndEnabled;

        #endregion

        #region Public API

        public bool CanBeTargetedBy(Transform attacker) {
            return IsTargetable && attacker != null && attacker.root != transform.root;
        }

        public void SetTargetable(bool targetable) {
            isTargetable = targetable;
        }

        #endregion
    }
}