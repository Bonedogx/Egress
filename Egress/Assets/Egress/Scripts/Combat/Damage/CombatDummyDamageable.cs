using Blackbox.Core.Logger;
using UnityEngine;

namespace Egress.Scripts.Combat.Damage {
    public class CombatDummyDamageable : MonoBehaviour, IDamageable {
        [Header("Health")]
        [SerializeField, Min(0f)]
        private float maxHealth = 100f;

        [SerializeField, Min(0f)]
        private float currentHealth = 100f;

        [Header("Debug")]
        [SerializeField] private bool showLogs = true;

        public bool CanReceiveDamage => currentHealth > 0f;

        private void Awake() {
            currentHealth = maxHealth;
        }

        public void ReceiveDamage(DamageInfo damageInfo) {
            if (!CanReceiveDamage)
                return;

            currentHealth = Mathf.Max(
                0f,
                currentHealth - damageInfo.Amount
            );

            CustomLogger.Log(
                showLogs,
                $"{name} took {damageInfo.Amount:F1} damage. " +
                $"Region: {damageInfo.Region}. " +
                $"Health: {currentHealth:F1}/{maxHealth:F1}."
            );

            if (currentHealth <= 0f) {
                CustomLogger.Log(
                    showLogs,
                    $"{name} has been defeated."
                );
            }
        }
    }
}