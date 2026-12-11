using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class AliveState : State {
        public readonly GroundedState Grounded;
        public readonly AirborneState Airborne;
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public AliveState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
            Grounded = new GroundedState(this, ctx, root);
            Airborne = new AirborneState(this, ctx, root);
        }

        protected override State GetInitialState() => ctx.IsGrounded ? Grounded : Airborne;
        protected override State GetTransition() => ctx.IsDead ? root.Dead : null;
    }
}