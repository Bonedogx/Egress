using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class GroundedState : State {
        public readonly WalkingState Walking;
        public readonly SprintingState Sprinting;
        public readonly CrouchingState Crouching;
        public readonly SlidingState Sliding;
        public readonly MantlingState Mantling;

        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public GroundedState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;

            Walking = new WalkingState(this, ctx, root);
            Sprinting = new SprintingState(this, ctx, root);
            Crouching = new CrouchingState(this, ctx, root);
            Sliding = new SlidingState(this, ctx, root);
            Mantling = new MantlingState(this, ctx, root);
        }

        protected override State GetInitialState() {
            if (ctx.WantsMantle) return Mantling;

            if (ctx.CrouchHeld || !ctx.HasHeadClearance)
                return ctx.CanSlide ? Sliding : Crouching;

            return ctx.WantsToSprint ? Sprinting : Walking;
        }

        protected override State GetTransition() {
            // A mantle leaves the ground intentionally.
            if (ActiveChild == Mantling)
                return null;

            if (ctx.JumpBuffer.HasBuffer &&
                ctx.HasHeadClearance &&
                !ctx.WantsMantle)
                return root.Jumping;

            if (!ctx.IsGrounded)
                return root.Airborne;

            return null;
        }

        protected override void OnExit() => ctx.CoyoteTimer.Start();
    }
}