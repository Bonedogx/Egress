using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class FallingState : State {
        private readonly PlayerCtx _ctx;

        private AirborneState Airborne => (AirborneState)Parent;

        public FallingState(
            PlayerCtx context,
            AirborneState parent
        ) : base(null, parent) {
            _ctx = context;
        }

        protected override State GetTransition() {
            // Allows a coyote-time jump to return the player
            // to the rising state.
            if (_ctx.IsJumping || _ctx.Velocity.y > 0.01f) {
                return Airborne.Rising;
            }

            return null;
        }
    }
}