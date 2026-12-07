using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class CrouchingState : PlayerLocomotionState {
        private GroundedState Grounded => (GroundedState)Parent;

        public CrouchingState(
            PlayerCtx context,
            GroundedState parent
        ) : base(context, parent) { }

        protected override State GetTransition() {
            // Remain crouched while the button is held.
            if (Context.CrouchHeld)
                return null;

            // Only leave the state when the motor can
            // successfully restore the standing capsule.
            if (!Context.Motor.TrySetCrouched(false))
                return null;

            return Grounded.GetMovementState();
        }
    }
}