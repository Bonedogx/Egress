using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class GroundedState : State {
        public readonly WalkingState Walking;
        public readonly SprintingState Sprinting;
        public readonly CrouchingState Crouching;
        public readonly SlidingState Sliding;
        public readonly MantlingState Mantling;
        public readonly DiveLandingState DiveLanding;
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
            DiveLanding = new DiveLandingState(this, ctx, root);
        }

        // Picks the right child on arrival so a landing doesn't waste a transition.
        protected override State GetInitialState() {
            if (ctx.WantsMantle) return Mantling;
            if (ctx.DiveLandPending) return DiveLanding; // we arrived from a dive
            if (ctx.CrouchHeld || !ctx.HasHeadClearance) return ctx.CanSlide ? Sliding : Crouching;
            return ctx.WantsToSprint ? Sprinting : Walking;
        }

        protected override State GetTransition() {
            // A mantle leaves the ground on purpose, so don't treat it as falling or jumping.
            if (ActiveChild == Mantling) return null;

            // Stuck on the ground after a dive until DiveLanding lets go (it still falls if the floor ends).
            bool canJump = ActiveChild != DiveLanding;

            // A jump next to a climbable ledge is a mantle instead (the leaf states pick that up).
            if (canJump && ctx.JumpBuffer.HasBuffer && ctx.HasHeadClearance && !ctx.WantsMantle) return root.Jumping;
            if (!ctx.IsGrounded) return root.Airborne;
            return null;
        }

        // Walking off a ledge opens the coyote window. If we left by jumping, Jumping.OnEnter closes it again.
        protected override void OnExit() => ctx.CoyoteTimer.Start();
    }
}