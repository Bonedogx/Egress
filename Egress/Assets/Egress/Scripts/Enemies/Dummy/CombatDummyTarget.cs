using System;
using Blackbox.Runtime.Services.EventBus;
using Egress.Scripts.Combat.Events;
using Egress.Scripts.Combat.Targeting;
using UnityEngine;

namespace Egress.Scripts.Enemies.Dummy {
    public class CombatDummyTarget : MonoBehaviour, ICombatTarget {
        #region Inspector Fields
        
        [Header("Health")]
        [SerializeField] private DummyHealth dummyHealth;

        [Header("Target")]
        [SerializeField] private Transform targetPoint;
        [SerializeField] private bool isTargetable = true;

        #endregion
        
        #region Public Fields

        public event Action<float, bool, Vector3> OnHitEvent;
        public event Action<Vector3, Vector3, float> OnHitReaction;
        
        #endregion
        
        #region Private Fields

        private EventBinding<HitEvent> _hitEventBinding;

        #endregion

        #region Properties

        public Transform TargetTransform => transform;

        public Transform TargetPoint => targetPoint != null ? targetPoint : transform;

        public bool IsTargetable =>
            isTargetable && isActiveAndEnabled;

        #endregion
        
        #region Unity Lifecycle 
        private void Start() {
            _hitEventBinding = new EventBinding<HitEvent>(ReceiveHitEvent);
            EventBus<HitEvent>.AddBinding(_hitEventBinding);
        }

        private void OnDisable() {
            EventBus<HitEvent>.RemoveBinding(_hitEventBinding);
        }
        
        #endregion

        #region Public API

        public bool CanBeTargetedBy(Transform attacker) {
            return IsTargetable && attacker != null && attacker.root != transform.root;
        }

        public void SetTargetable(bool targetable) {
            isTargetable = targetable;
        }

        #endregion
        
        #region Private API

        private void ReceiveHitEvent(HitEvent hitEvent) {
            if (this == hitEvent.CombatTarget) {
                OnHitEvent?.Invoke(hitEvent.DamageAmount, hitEvent.ShouldStun, hitEvent.HitHitOrigin);
                var impactDirection = transform.position - hitEvent.HitHitOrigin;
                OnHitReaction?.Invoke(hitEvent.HitHitOrigin, impactDirection, 1f);
            }
        }
        
        #endregion
    }
}