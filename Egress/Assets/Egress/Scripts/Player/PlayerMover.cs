using UnityEngine;

namespace Egress.Scripts.Player {
    public class PlayerMover{
        public void Move(Rigidbody rb, Vector2 inputDirection, Vector3 camForward) {
            rb.linearVelocity = camForward.normalized * inputDirection.magnitude;
        }

        public void Velocity(Rigidbody rb, Vector3 inputDirection, Vector3 camForward, Vector3 camRight) {
            
        }
    }
}