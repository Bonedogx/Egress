using System.Collections.Generic;
using UnityEngine;

namespace Egress.Scripts.Combat.Targeting {
    public static class CombatTargetRegistry {
        private static readonly HashSet<ICombatTarget> targets = new();

        public static IReadOnlyCollection<ICombatTarget> Targets => targets;

        public static void Register(ICombatTarget target) {
            if (IsValid(target))
                targets.Add(target);
        }

        public static void Unregister(ICombatTarget target) {
            if (!ReferenceEquals(target, null))
                targets.Remove(target);
        }

        public static bool IsValid(ICombatTarget target) {
            if (ReferenceEquals(target, null))
                return false;

            Component component = target as Component;

            if (component == null ||
                !component.gameObject.activeInHierarchy)
                return false;

            Behaviour behaviour = component as Behaviour;

            return behaviour == null || behaviour.isActiveAndEnabled;
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration
        )]
        private static void Clear() {
            targets.Clear();
        }
    }
}