using Blackbox.Core.Utils;
using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    [CreateAssetMenu(fileName = "PlayerControllerData", menuName = "Egress/PlayerController/PlayerControllerData")]
    public class PlayerControllerData : ScriptableObject {
        [Header("Input")]
        [Min(0f)] public float jumpBufferTime = 0.12f;
        [Min(0f)] public float coyoteTime = 0.12f;

        [Header("Sensors")]
        [Min(0f)] public float forwardProbeDistance = 0.75f;
        [Min(0f)] public float ceilingProbeDistance = 0.3f;
        
        [Header("Movement")] 
        public float moveSpeed = 5f;
        public float groundAcceleration = 25f;
        public float airAcceleration = 8f;
        
        [Header("Sprinting")]
        [Min(0f)] public float sprintSpeed = 7.5f;
        
        [Header("Crouching")]
        [Min(0.1f)] public float crouchHeight = 1.1f;
        [Min(0f)] public float crouchMoveSpeed = 2.5f;

        [Header("Rotation")] 
        public float rotationSpeed = 720f;

        [Header("Jump")] 
        public float jumpHeight = 1.5f;

        [Header("Gravity")] 
        public float gravity = -25f;
        public float terminalVelocity = 40f;

        [Header("Grounding")] public float slopeLimit = 50f;
        public float groundProbeDistance = 0.2f;
        public float skinWidth = 0.02f;
        
        
        [Header("Collision")]
        public LayerMask collisionMask = ~0;
        public int maxCollisionIterations = 3;
    }
}