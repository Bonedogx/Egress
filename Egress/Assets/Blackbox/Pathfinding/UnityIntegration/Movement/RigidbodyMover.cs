using Blackbox.Core.Attributes;
using Blackbox.Pathfinding.Navigation;
using Blackbox.Pathfinding.UnityIntegration.Movement;
using UnityEngine;

namespace Blackbox.Pathfinding.Movement {
    /// <summary>
    /// Drives a non-kinematic Rigidbody by setting its velocity each physics step, limited by the agent's
    /// acceleration and deceleration. The limiter starts from the body's real velocity, so collisions and
    /// pushes are respected rather than overwritten by a remembered value.
    /// </summary>
    /// <remarks>
    /// By default only horizontal (XZ) velocity is controlled and gravity owns Y, which keeps the body on
    /// slopes. Turn on <c>Control Vertical</c> for flying agents or bodies without gravity.
    /// </remarks>
    [RequireComponent(typeof(Rigidbody))]
    public class RigidbodyMover : NavigationMover {
        #region Inspector
        [Title("Rigidbody")]
        [Tooltip("Also drive vertical velocity from the path. Leave off for gravity-driven characters.")]
        [SerializeField] private bool controlVertical;
        #endregion

        private Rigidbody body;

        protected override void Awake() {
            base.Awake();
            body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate() {
            float dt = Time.fixedDeltaTime;
            if (dt <= 0f) return;

            SteeringSettings limits = Agent.Settings;
            Vector3 current = body.linearVelocity;
            Vector3 desired = Agent.DesiredVelocity;

            if (!controlVertical) {
                current.y = 0f;
                desired.y = 0f;
            }

            Vector3 next = VelocityLimiter.Step(current, desired, dt, limits.Acceleration, limits.Deceleration);
            body.linearVelocity = controlVertical ? next : new Vector3(next.x, body.linearVelocity.y, next.z);
            body.MoveRotation(ComputeRotation(body.rotation, next, dt));

            // Report only what this mover controls, so falling speed does not inflate the waypoint tolerance.
            Agent.ReportVelocity(next);
        }

        protected override void OnTeleported(Vector3 position) {
            body.position = position;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }
    }
}