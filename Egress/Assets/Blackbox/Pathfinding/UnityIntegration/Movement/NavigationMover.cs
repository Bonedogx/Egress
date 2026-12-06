using Blackbox.Core.Attributes;
using Blackbox.Pathfinding.Navigation;
using UnityEngine;

namespace Blackbox.Pathfinding.UnityIntegration.Movement {
    /// <summary>
    /// Shared base for movers that apply a <see cref="NavigationAgent"/>'s desired velocity to an object.
    /// Handles the agent reference, teleport notifications and turning to face the direction of travel.
    /// A mover never calculates paths; it only consumes what the agent publishes.
    /// </summary>
    [RequireComponent(typeof(NavigationAgent))]
    public abstract class NavigationMover : MonoBehaviour {
        #region Inspector
        [Title("Rotation")]
        [Tooltip("Degrees per second the object turns to face its direction of travel. 0 disables turning.")]
        [SerializeField, Min(0f)] private float turnSpeedDegrees = 540f;

        [Tooltip("Below this horizontal speed (m/s) the object stops turning, so it does not spin while standing still.")]
        [SerializeField, Min(0f)] private float minSpeedToTurn = 0.1f;
        #endregion

        #region Public State
        /// <summary>The agent this mover reads from.</summary>
        protected NavigationAgent Agent { get; private set; }
        #endregion

        #region Unity Lifecycle
        protected virtual void Awake() => Agent = GetComponent<NavigationAgent>();

        protected virtual void OnEnable() => Agent.Teleported += OnTeleported;

        protected virtual void OnDisable() {
            if (!Agent) return;
            Agent.Teleported -= OnTeleported;
            Agent.ReportVelocity(Vector3.zero);
        }
        #endregion

        #region Extension Points
        /// <summary>Called after the agent is teleported. Reset any internal velocity or physics state here.</summary>
        protected abstract void OnTeleported(Vector3 position);
        #endregion

        #region Helpers
        /// <summary>Turns <paramref name="current"/> towards the horizontal direction of <paramref name="velocity"/>.</summary>
        protected Quaternion ComputeRotation(Quaternion current, Vector3 velocity, float deltaTime) {
            if (turnSpeedDegrees <= 0f) return current;

            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            if (flat.sqrMagnitude <= minSpeedToTurn * minSpeedToTurn) return current;

            return Quaternion.RotateTowards(current, Quaternion.LookRotation(flat), turnSpeedDegrees * deltaTime);
        }
        #endregion
    }
}