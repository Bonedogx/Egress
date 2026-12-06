using Blackbox.Pathfinding.Movement;
using Blackbox.Pathfinding.Navigation;
using UnityEngine;

namespace Blackbox.Pathfinding.UnityIntegration.Movement {
    /// <summary>
    /// Moves the Transform directly with the agent's desired velocity, limited by the agent's acceleration
    /// and deceleration. No physics: it ignores collisions and gravity and follows the path's full 3D shape.
    /// Use it for simple characters, prototypes and tests; use <see cref="RigidbodyMover"/> when physics matters.
    /// </summary>
    public class TransformMover : NavigationMover {
        private Vector3 velocity;

        private void Update() {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            SteeringSettings limits = Agent.Settings;
            velocity = VelocityLimiter.Step(velocity, Agent.DesiredVelocity, dt, limits.Acceleration, limits.Deceleration);

            transform.position += velocity * dt;
            transform.rotation = ComputeRotation(transform.rotation, velocity, dt);
            Agent.ReportVelocity(velocity);
        }

        protected override void OnTeleported(Vector3 position) => velocity = Vector3.zero;
    }
}