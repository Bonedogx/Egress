
using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Combat.Hitboxes {
    public enum HurtboxRegion {
        Head,
        Neck,
        Torso,
        Pelvis,
        LeftArm,
        RightArm,
        LeftLeg,
        RightLeg,
        Custom
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour {
        #region Inspector Fields

        [Header("Identification")]
        [SerializeField] private string id;
        [SerializeField] private HurtboxRegion region = HurtboxRegion.Torso;

        [Header("Damage")]
        [SerializeField, Min(0f)]
        private float damageMultiplier = 1f;

        [Header("Collider")]
        [SerializeField] private Collider hurtboxCollider;

        #endregion

        #region Private Fields

        private ICombatTarget _owner;

        #endregion

        #region Public Properties

        public ICombatTarget Owner => _owner;

        public Collider Collider {
            get {
                CacheCollider();
                return hurtboxCollider;
            }
        }

        public string Id => id;
        public HurtboxRegion Region => region;
        public float DamageMultiplier => damageMultiplier;

        public bool IsColliderEnabled =>
            Collider != null && Collider.enabled;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            CacheCollider();

            if (hurtboxCollider == null) {
                Debug.LogError(
                    $"Hurtbox '{name}' requires a Collider.",
                    this
                );

                enabled = false;
                return;
            }

            hurtboxCollider.isTrigger = true;

            CacheOwner();
        }

        #endregion

        #region Initialization

        private void CacheCollider() {
            if (hurtboxCollider == null)
                hurtboxCollider = GetComponent<Collider>();
        }

        private void CacheOwner() {
            if (_owner != null)
                return;

            MonoBehaviour[] behaviours =
                GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour behaviour in behaviours) {
                if (behaviour is ICombatTarget target) {
                    _owner = target;
                    return;
                }
            }
        }

        #endregion

        #region Public API

        public void AssignOwner(ICombatTarget owner) {
            _owner = owner;
        }

        public void SetColliderEnabled(bool value) {
            CacheCollider();

            if (hurtboxCollider != null)
                hurtboxCollider.enabled = value;
        }

        public void SetDamageMultiplier(float multiplier) {
            damageMultiplier = Mathf.Max(0f, multiplier);
        }

        #endregion
    }
}
