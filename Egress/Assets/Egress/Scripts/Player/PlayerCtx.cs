using Blackbox.Utils;
using Unity.VisualScripting;
using UnityEngine;

namespace Egress.Scripts.Player {
    public class PlayerCtx {
        public Vector2 MoveInput { get; set; }
        public Animator Animator;
        public bool SprintHeld { get; set; }
        public bool IsGrounded => Data.GroundSensor.HasDetectedHit();
        public void BufferJump() => Data.JumpBuffer.Set();
        public void BufferDodge() => Data.DodgeBuffer.Set();
        public void BufferStun() => Data.StunBuffer.Set();

        public PlayerControllerData Data;
        public PlayerInputReader InputReader;
        public PlayerController player;
        public PlayerMover PlayerMover;
        public Rigidbody Rb;
        public CapsuleCollider Collider;

        public PlayerCtx(PlayerControllerData data, PlayerMover playerMover, Rigidbody rb, CapsuleCollider collider) {
            Data = data;
            PlayerMover = playerMover;
            Rb = rb;
            Collider = collider;
        }
    }
}