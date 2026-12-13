using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    public interface ICombatTarget {
        Transform TargetTransform { get; }

        Transform TargetPoint { get; }

        bool IsTargetable { get; }

        bool CanBeTargetedBy(Transform attacker);
    }
}