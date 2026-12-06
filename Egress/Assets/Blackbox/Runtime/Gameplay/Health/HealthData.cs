using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Health {
    [CreateAssetMenu(fileName = "HealthComponentData", menuName = "Blackbox/Health/HealthData", order = 1)]
    public class HealthData : ScriptableObject {
        #region Data
        [Header("Health Settings")]
        [Tooltip("The starting and maximum health value.")]
        [Range (1, 500), SerializeField] private int maxHealth = 100;
        [Header("Defense Settings")]
        [Tooltip("Reduces incoming damage by a flat amount.")]
        [Range (0, 50), SerializeField] private int defense = 0;

        // Public properties to access the data safely
        public int MaxHealth => maxHealth;
        public int Defense => defense;
    
    
        #endregion
    }
}