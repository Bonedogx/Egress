using System;
using Blackbox.Runtime.Gameplay.Health;
using UnityEngine;

namespace Egress.Scripts.Enemies.Dummy {
    [RequireComponent(typeof(CombatDummyTarget))]
    public class DummyHealth : HealthComponent {
        #region Inspector Fields

        [SerializeField, Min(1)]
        private int startingHealth = 100;

        #endregion
        
        #region Private Fields

        private CombatDummyTarget _dummy;
        
        #endregion

        #region Unity Lifecycle

        private void Awake() {
            SetStartingHealth(startingHealth);
        }

        private void Start() {
            _dummy = GetComponent<CombatDummyTarget>();
            _dummy.OnHitEvent += ApplyDamage;
        }

        private void OnDisable() {
            _dummy.OnHitEvent -= ApplyDamage;
        }

        #endregion

        #region Public API

        public void ApplyDamage(float damageAmount, bool shouldStun, Vector3 hitOrigin) {
            if (IsDead || damageAmount <= 0f)
                return;

            TakeDamage(Mathf.RoundToInt(damageAmount));
        }

        #endregion
    }
}