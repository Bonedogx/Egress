using System;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Enemies.Dummy {
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DummyHealth))]
    public class CombatDummyTarget : MonoBehaviour, ICombatTarget {
        #region Inspector Fields

        [Header("Health")] [SerializeField] private DummyHealth dummyHealth;

        [Header("Target")] [SerializeField] private Transform targetPoint;
        [SerializeField] private bool isTargetable = true;

        #endregion

        #region Events

        public event Action<float, bool, Vector3> OnHitEvent;
        public event Action<Vector3, Vector3, float> OnHitReaction;

        #endregion

        #region Private Fields

        private EventBinding<HitEvent> _hitEventBinding;

        #endregion

        #region Properties

        public Transform TargetTransform => transform;

        public Transform TargetPoint => targetPoint != null
            ? targetPoint
            : transform;

        public bool IsTargetable =>
            isTargetable &&
            isActiveAndEnabled &&
            dummyHealth != null &&
            !dummyHealth.IsDead;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            if (dummyHealth == null)
                dummyHealth = GetComponent<DummyHealth>();
        }

        private void OnEnable() {
            if (dummyHealth != null)
                OnHitEvent += dummyHealth.ApplyDamage;

            _hitEventBinding = new EventBinding<HitEvent>(ReceiveHitEvent);
            EventBus<HitEvent>.AddBinding(_hitEventBinding);
        }

        private void OnDisable() {
            EventBus<HitEvent>.RemoveBinding(_hitEventBinding);

            if (dummyHealth != null)
                OnHitEvent -= dummyHealth.ApplyDamage;
        }

        #endregion

        #region Public API

        public bool CanBeTargetedBy(Transform attacker) {
            return IsTargetable &&
                   attacker != null &&
                   attacker.root != transform.root;
        }

        public void SetTargetable(bool targetable) {
            isTargetable = targetable;
        }

        #endregion

        #region Private API

        private void ReceiveHitEvent(HitEvent hitEvent) {
            if (!ReferenceEquals(hitEvent.CombatTarget, this) || !IsTargetable)
                return;

            OnHitEvent?.Invoke(hitEvent.DamageAmount, hitEvent.ShouldStun, hitEvent.HitOrigin);

            Vector3 hitPoint = TargetPoint.position;

            if ((hitPoint - transform.position).sqrMagnitude < 0.001f)
                hitPoint += transform.up * 0.75f;

            Vector3 impactDirection = hitPoint - hitEvent.HitOrigin;

            OnHitReaction?.Invoke(hitPoint, impactDirection, 1f);
        }

        #endregion
    }
}