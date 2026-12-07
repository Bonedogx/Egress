using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class RisingState : PlayerLocomotionState {
        private AirborneState Airborne => (AirborneState)Parent;

        public RisingState(
            PlayerCtx context,
            AirborneState parent
        ) : base(context, parent) { }

        protected override State GetTransition() {
            if (Context.Velocity.y <= 0f) {
                Context.IsJumping = false;
                return Airborne.Falling;
            }

            return null;
        }
    }
}