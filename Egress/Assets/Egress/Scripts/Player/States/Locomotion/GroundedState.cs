using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class GroundedState : State {
        private readonly PlayerCtx _ctx;

        public readonly IdleState Idle;
        public readonly MovingState Moving;

        private PlayerRootState Root => (PlayerRootState)Parent;

        public GroundedState(
            PlayerCtx context,
            PlayerRootState parent
        ) : base(null, parent) {
            _ctx = context;

            Idle = new IdleState(context, this);
            Moving = new MovingState(context, this);
        }

        protected override State GetInitialState() {
            return _ctx.MoveInput.sqrMagnitude > 0.0001f
                ? Moving
                : Idle;
        }

        protected override State GetTransition() {
            // Jumping or leaving the ground.
            if (!_ctx.Motor.State.IsGrounded || _ctx.IsJumping) {
                return Root.Airborne;
            }

            // Consume a buffered jump only when the motor
            // successfully accepts the jump request.
            if (_ctx.JumpBuffer.HasBuffer &&
                _ctx.Motor.TryJump()) {

                _ctx.JumpBuffer.Consume();
                return Root.Airborne;
            }

            return null;
        }
    }
}