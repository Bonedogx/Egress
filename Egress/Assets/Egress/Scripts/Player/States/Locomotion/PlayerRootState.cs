using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class PlayerRootState : State {
        private readonly PlayerCtx _ctx;

        public readonly GroundedState Grounded;
        public readonly AirborneState Airborne;

        public PlayerRootState(PlayerCtx context) : base(null) {
            _ctx = context;

            Grounded = new GroundedState(context, this);
            Airborne = new AirborneState(context, this);
        }

        protected override State GetInitialState() {
            return _ctx.Motor.State.IsGrounded
                ? Grounded
                : Airborne;
        }
    }
}