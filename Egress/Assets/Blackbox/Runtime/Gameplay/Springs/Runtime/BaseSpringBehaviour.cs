using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Base MonoBehaviour for spring-driven components (SpringToRotation, SpringToScale, etc.).
    /// Exposes the shared Damping/Stiffness inspector fields so every spring behaviour looks and
    /// tunes the same way.
    /// </summary>
    [AddComponentMenu("Blackbox/Springs/Base Spring")]
    public class BaseSpringBehaviour : MonoBehaviour{
        #region Inspector
        [Title("Spring Settings")]
        [Tooltip("How quickly the spring's oscillation settles. Higher values reduce bounce and reach the target faster.")]
        [LabelText("Damping Setting")]
        [SerializeField] [Range(0.01f, 100f)] 
        protected float Damping = 25;
        
        [Tooltip("How strongly the spring pulls toward its target value. Higher values react faster but can overshoot more.")]
        [LabelText("Stiffness Setting")]
        [SerializeField] [Range(0.01f, 500f)]
        protected float Stiffness = 169f;

        #endregion
    }
}