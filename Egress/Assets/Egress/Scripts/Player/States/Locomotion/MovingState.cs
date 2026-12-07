using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class MovingState : PlayerLocomotionState {
        private GroundedState Grounded => (GroundedState)Parent;

        public MovingState(
            PlayerCtx context,
            GroundedState parent
        ) : base(context, parent) { }

        protected override State GetTransition() {
            if (Context.CrouchHeld &&
                Context.Motor.TrySetCrouched(true)) {
                return Grounded.Crouching;
            }

            if (Context.MoveInput.sqrMagnitude <= 0.0001f) {
                return Grounded.Idle;
            }

            if (Context.SprintHeld) {
                return Grounded.Sprinting;
            }

            return null;
        }
    }
}