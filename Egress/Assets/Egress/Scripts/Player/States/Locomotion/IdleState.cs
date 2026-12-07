using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class IdleState : PlayerLocomotionState {
        private GroundedState Grounded => (GroundedState)Parent;

        public IdleState(
            PlayerCtx context,
            GroundedState parent
        ) : base(context, parent) { }

        protected override State GetTransition() {
            if (Context.CrouchHeld &&
                Context.Motor.TrySetCrouched(true)) {
                return Grounded.Crouching;
            }

            if (Context.MoveInput.sqrMagnitude > 0.0001f) {
                return Context.SprintHeld
                    ? Grounded.Sprinting
                    : Grounded.Moving;
            }

            return null;
        }
    }
}