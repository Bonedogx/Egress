using UnityEngine;
using UnityEngine.InputSystem;

namespace Egress.Scripts.Player.PlayerAnimation {
    public class PlayerAnimationTest : MonoBehaviour {
        [SerializeField] private PlayerAnimationPlayer animationPlayer;

        private void Update() {
            if (Keyboard.current == null)
                return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame)
                animationPlayer.Play(PlayerAnimationId.Idle);

            if (Keyboard.current.digit2Key.wasPressedThisFrame)
                animationPlayer.Play(PlayerAnimationId.Walk);

            if (Keyboard.current.digit3Key.wasPressedThisFrame)
                animationPlayer.Play(PlayerAnimationId.Run);

            if (Keyboard.current.digit4Key.wasPressedThisFrame)
                animationPlayer.Play(PlayerAnimationId.JumpStart);

            if (Keyboard.current.digit5Key.wasPressedThisFrame)
                animationPlayer.Play(PlayerAnimationId.FallLoop);
        }
    }
}