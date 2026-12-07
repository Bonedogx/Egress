using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class RisingState : State {
        private readonly PlayerCtx _ctx;

        private AirborneState Airborne => (AirborneState)Parent;

        public RisingState(
            PlayerCtx context,
            AirborneState parent
        ) : base(null, parent) {
            _ctx = context;
        }

        protected override State GetTransition() {
            if (_ctx.Velocity.y <= 0f) {
                _ctx.IsJumping = false;
                return Airborne.Falling;
            }

            return null;
        }
    }
}