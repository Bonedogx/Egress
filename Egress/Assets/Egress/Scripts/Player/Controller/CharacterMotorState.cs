using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    public readonly struct CharacterMotorState {
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Vector3 Velocity { get; }

        public bool IsGrounded { get; }
        public Vector3 GroundNormal { get; }
        public Vector3 GroundPoint { get; }
        public Collider GroundCollider { get; }

        /// <summary>
        /// Velocity projected onto the horizontal plane.
        /// </summary>
        public Vector3 PlanarVelocity => Vector3.ProjectOnPlane(Velocity, Vector3.up);

        /// <summary>
        /// Velocity along the world's vertical axis.
        /// </summary>
        public float VerticalVelocity => Velocity.y;

        public CharacterMotorState(Vector3 position, Quaternion rotation, Vector3 velocity,
            bool isGrounded, Vector3 groundNormal, Vector3 groundPoint, Collider groundCollider) {
            
            Position = position;
            Rotation = rotation;
            Velocity = velocity;
            IsGrounded = isGrounded;
            GroundNormal = isGrounded ? groundNormal : Vector3.up;
            GroundPoint = groundPoint;
            GroundCollider = groundCollider;
        }
    }
}