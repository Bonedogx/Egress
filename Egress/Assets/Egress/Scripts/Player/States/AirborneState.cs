using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class AirborneState : State {
        public readonly FallingState Falling;
        public readonly JumpingState Jumping;

        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public AirborneState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;

            Falling = new FallingState(this, ctx, root);
            Jumping = new JumpingState(this, ctx, root);
        }

        protected override State GetInitialState() => Falling;

        protected override State GetTransition() =>
            ctx.IsGrounded ? root.Grounded : null;
    }
}