using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class FallingState : PlayerLocomotionState {
        private AirborneState Airborne => (AirborneState)Parent;

        public FallingState(
            PlayerCtx context,
            AirborneState parent
        ) : base(context, parent) { }

        protected override State GetTransition() {
            if (Context.IsJumping || Context.Velocity.y > 0.01f) {
                return Airborne.Rising;
            }

            return null;
        }
    }
}