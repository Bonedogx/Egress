using System;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Health {
    /// <summary>
    /// Lightweight health component used to create other health components
    /// via the <c>normalizedHealth</c> property.
    /// </summary>
    public abstract class HealthComponent : MonoBehaviour {
        #region Inspector Fields
        [Title("Health Component")]
        [LabelText("Maximum Health")]
        [SerializeField] private int maxHealth = 100;
        
        [LabelText("Current Health")]
        [SerializeField] private int _current;
        #endregion
        
        #region Public Properties
        public float CurrentHealth => _current;
        public float normalizedHealth => maxHealth > 0 ? (float)_current / maxHealth : 0f;
        public bool IsDead => _current <= 0;
        
        public event Action<int, int> OnHealthChanged; // (current, max)
        public event Action OnDied;
        #endregion
        
        #region Public API
        public void SetStartingHealth(int startingHealth) => _current = startingHealth;
        
        /// <summary>Sets the max health and optionally refills to the new maximum.</summary>
        public void SetMaxHealth(int value, bool refillToMax = true) {
            maxHealth = value;
            if (refillToMax) _current = value;
        }

        public void TakeDamage(int amount) {
            if (IsDead || amount <= 0) return;
            _current = (int)Mathf.Max(0, _current - amount);
            OnHealthChanged?.Invoke(_current, maxHealth);
            if (_current == 0) OnDied?.Invoke();
        }

        public void Heal(int amount) {
            if (IsDead || amount <= 0) return;
            _current = Mathf.Min(maxHealth, _current + amount);
            OnHealthChanged?.Invoke(_current, maxHealth);
        }
        #endregion
    }
}