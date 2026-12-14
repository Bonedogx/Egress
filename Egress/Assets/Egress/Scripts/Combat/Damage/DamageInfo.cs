using Egress.Scripts.Combat.Hitboxes;
using UnityEngine;

namespace Egress.Scripts.Combat.Damage {
    /// <summary>
    /// Contains the information about an individual damage instance.
    /// </summary>
    public readonly struct DamageInfo {
        public readonly float BaseAmount;
        public readonly Transform Source;
        public readonly Hurtbox HitHurtbox;
        public readonly Vector3 HitPoint;
        public readonly Vector3 HitDirection;

        /// <summary>
        /// Final damage after applying the struck Hurtbox multiplier.
        /// </summary>
        public float Amount {
            get {
                float multiplier = HitHurtbox != null
                    ? HitHurtbox.DamageMultiplier
                    : 1f;

                return Mathf.Max(0f, BaseAmount * multiplier);
            }
        }

        public HurtboxRegion Region =>
            HitHurtbox != null
                ? HitHurtbox.Region
                : HurtboxRegion.Custom;

        public DamageInfo(
            float baseAmount,
            Transform source,
            Hurtbox hitHurtbox,
            Vector3 hitPoint,
            Vector3 hitDirection
        ) {
            BaseAmount = Mathf.Max(0f, baseAmount);
            Source = source;
            HitHurtbox = hitHurtbox;
            HitPoint = hitPoint;

            HitDirection = hitDirection.sqrMagnitude > 0.0001f
                ? hitDirection.normalized
                : Vector3.zero;
        }
    }
}