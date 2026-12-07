using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class SprintingState : PlayerLocomotionState {
        private GroundedState Grounded => (GroundedState)Parent;

        public SprintingState(
            PlayerCtx context,
            GroundedState parent
        ) : base(context, parent) { }

        protected override void OnLocomotionEnter() {
            Context.IsSprinting = true;
        }

        protected override void OnLocomotionExit() {
            Context.IsSprinting = false;
        }

        protected override State GetTransition() {
            // Crouching takes priority over sprinting.
            if (Context.CrouchHeld &&
                Context.Motor.TrySetCrouched(true)) {
                return Grounded.Crouching;
            }

            // Sprinting requires movement input.
            if (Context.MoveInput.sqrMagnitude <= 0.0001f) {
                return Grounded.Idle;
            }

            // Releasing sprint returns to normal movement.
            if (!Context.SprintHeld) {
                return Grounded.Moving;
            }

            return null;
        }
    }
}