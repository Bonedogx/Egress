using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class AirborneState : State {
        private readonly PlayerCtx _ctx;

        public readonly RisingState Rising;
        public readonly FallingState Falling;

        private PlayerRootState Root => (PlayerRootState)Parent;

        public AirborneState(
            PlayerCtx context,
            PlayerRootState parent
        ) : base(null, parent) {
            _ctx = context;

            Rising = new RisingState(context, this);
            Falling = new FallingState(context, this);
        }

        protected override State GetInitialState() {
            return _ctx.IsJumping || _ctx.Velocity.y > 0.01f
                ? Rising
                : Falling;
        }

        protected override State GetTransition() {
            // Try to restore standing height when crouch is released.
            // If there is no room, the player remains crouched.
            if (_ctx.IsCrouching && !_ctx.CrouchHeld) {
                _ctx.Motor.TrySetCrouched(false);
            }

            // Landing.
            if (_ctx.Motor.State.IsGrounded && !_ctx.IsJumping) {
                return Root.Grounded;
            }

            // A buffered request can still be accepted during
            // the motor's coyote-time window.
            if (_ctx.JumpBuffer.HasBuffer &&
                _ctx.Motor.TryJump()) {
                _ctx.JumpBuffer.Consume();
            }

            return null;
        }
    }
}