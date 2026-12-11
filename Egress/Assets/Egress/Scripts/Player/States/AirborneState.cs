using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class AirborneState : State {
        public readonly FallingState Falling;
        public readonly JumpingState Jumping;
        public readonly DivingState Diving;
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public AirborneState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
            Falling = new FallingState(this, ctx, root);
            Jumping = new JumpingState(this, ctx, root);
            Diving = new DivingState(this, ctx);
        }

        // Not in the diagram: plain falling (walked off a ledge) needs a home, so it is the default child.
        protected override State GetInitialState() => Falling;

        protected override void OnEnter() => ctx.AirTime.Start();
        protected override void OnExit() => ctx.AirTime.Stop();

        protected override State GetTransition() => ctx.IsGrounded ? root.Grounded : null;
    }
}