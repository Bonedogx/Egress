using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Periodically nudges a 2D spring behaviour with a random velocity impulse, at a random
    /// interval within <see cref="nudgeFrequency"/>. Useful for idle "wobble" or ambient motion
    /// on UI elements or props without any manual triggering.
    /// </summary>
    /// <example>
    /// <code>
    /// // Attach next to a SprintToTarget2D and assign it as the "nudgeable" reference.
    /// // With autoNudge on, it will jiggle itself every 2-10 seconds.
    /// </code>
    /// </example>
    [AddComponentMenu("Blackbox/Springs/Vector2 Nudger")]
    public class Vector2Nudger : MonoBehaviour {
        #region Inspector
        [Required("Assign a BaseSpringBehaviour to receive the nudge.")]
        [Tooltip("The spring-driven behaviour that will receive the nudge impulses.")]
        public BaseSpringBehaviour nudgeable;
        
        [Tooltip("Impulse velocity applied to the spring on each nudge.")]
        public Vector3 nudgeAmount = new Vector2(0, 500);
        
        [ShowIf(nameof(autoNudge))]
        [Tooltip("Random range (min, max) of seconds between automatic nudges.")]
        public Vector2 nudgeFrequency = new Vector2(2, 10);
        
        [Tooltip("If true, nudges automatically on a random timer instead of requiring a manual call.")]
        public bool autoNudge = true;
        #endregion
        
        #region Private Fields
        private float lastNudgeTime;
        private float nextNudgeFrequency;
        #endregion
        
        #region Unity Lifecycle
        private void Awake() {
            nextNudgeFrequency = Random.Range(nudgeFrequency.x, nudgeFrequency.y);
        }

        private void Update() {
            if (autoNudge && lastNudgeTime + nextNudgeFrequency < Time.time) {
                Nudge();
            }
        }
        #endregion
        
        #region Public API
        /// <summary>
        /// Applies a nudge impulse to the assigned spring behaviour and resets the auto nudge timer. 
        /// </summary>
        [ContextMenu("Nudge")]
        [Button("Nudge")]
        public void Nudge() {
            (nudgeable as INudgeable<Vector2>)?.Nudge(nudgeAmount);
            lastNudgeTime = Time.time;
            nextNudgeFrequency = Random.Range(nudgeFrequency.x, nudgeFrequency.y);
        }
        #endregion
    }
}