using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Combat.Hitboxes {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour {
        private ICombatTarget _owner;
        private Collider _collider;

        public ICombatTarget Owner => _owner;

        private void Awake() {
            _collider = GetComponent<Collider>();

            // Hurtboxes are detected through trigger interactions.
            _collider.isTrigger = true;

            CacheOwner();
        }

        private void CacheOwner() {
            MonoBehaviour[] behaviours =
                GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour behaviour in behaviours) {
                if (behaviour is ICombatTarget target) {
                    _owner = target;
                    return;
                }
            }

            Debug.LogError(
                $"Hurtbox '{name}' could not find an ICombatTarget in its parent hierarchy.",
                this
            );
        }
    }
}