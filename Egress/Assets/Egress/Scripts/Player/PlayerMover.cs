using Blackbox.Utils;
using UnityEngine;

namespace Egress.Scripts.Player {
    public class PlayerMover {
        private PlayerCtx Ctx { get; set; }
        public void Move(PlayerController player, Rigidbody rb, PlayerControllerData data, Vector2 inputDirection, Transform camForward) {
            if (inputDirection.sqrMagnitude <= 0.0001f) return;

            Vector3 wishDir = player.transform.GetWishDirection(camForward, inputDirection);
            if (wishDir.sqrMagnitude <= 0.0001f) return;

            Quaternion targetRot = Quaternion.LookRotation(wishDir, Vector3.up);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, data.RotationSpeed * Time.fixedDeltaTime));
        }

        public void ApplyRootMotion(Rigidbody rb, Vector3 deltaPosition) {
            rb.MovePosition(rb.position + deltaPosition);
        }

        public void UpdateGravity() {
            
        }
    }
}