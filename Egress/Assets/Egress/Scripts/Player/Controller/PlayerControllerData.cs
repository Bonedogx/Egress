using UnityEngine;

namespace Egress.Scripts.Player.Controller {
    [CreateAssetMenu(fileName = "PlayerControllerData", menuName = "Egress/PlayerController/PlayerControllerData")]
    public class PlayerControllerData : ScriptableObject {
        [Header("Movement")] public float moveSpeed = 5f;
        public float groundAcceleration = 25f;
        public float airAcceleration = 8f;

        [Header("Rotation")] public float rotationSpeed = 720f;

        [Header("Jump")] public float jumpHeight = 1.5f;

        [Header("Gravity")] public float gravity = -25f;
        public float terminalVelocity = 40f;

        [Header("Grounding")] public float slopeLimit = 50f;
        public float groundProbeDistance = 0.2f;
        public float skinWidth = 0.02f;

        [Header("Collision")] public LayerMask collisionMask = ~0;
        public int maxCollisionIterations = 3;
    }
}