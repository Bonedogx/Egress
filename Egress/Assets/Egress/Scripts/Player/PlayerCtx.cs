using Blackbox.Utils;
using Unity.VisualScripting;
using UnityEngine;

namespace Egress.Scripts.Player {
    public class PlayerCtx {
        public Vector2 MoveInput { get; private set; }
        public bool IsSprinting { get; private set; }

        public bool IsGrounded => Data.GroundSensor.HasDetectedHit();
        public float VerticalVelocity;
        
        //Runtime Methods
        public void SetMove(Vector2 move) => MoveInput = move;
        public void SetSprinting(bool sprinting) => IsSprinting = sprinting;
        public void BufferJump() => Data.JumpBuffer.Set();
        public void BufferDodge() => Data.DodgeBuffer.Set();
        public void BufferStun() => Data.StunBuffer.Set();

        public PlayerControllerData Data;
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