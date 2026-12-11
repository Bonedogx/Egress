using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class SlidingState : State {
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public SlidingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
        }

        protected override void OnEnter() {
            ctx.SetCrouchHeight();
            ctx.CrouchBuffer.Consume();
            ctx.Motor.StartSlide();
        }

        protected override void OnUpdate(float deltaTime) => ctx.Motor.Slide(deltaTime);

        // A transition requested by a leaf that leaves its parent exits that leaf twice, so keep OnExit safe to repeat.
        // (Stop and Start both are.)
        protected override void OnExit() {
            ctx.SlideTimer.Stop();
            ctx.SlideCooldownTimer.Start();
        }

        protected override State GetTransition() {
            if (ctx.WantsMantle) return root.Mantling;

            // Crouch released and there is room to stand: get up (any speed above the gait glides off).
            if (!ctx.CrouchHeld && ctx.HasHeadClearance)
                return ctx.WantsToSprint ? root.Sprinting : root.Walking;

            // Out of speed on flat ground: settle into a crouch. Going downhill keeps the slide alive.
            if (ctx.HorizontalSpeed < ctx.Data.slideMinSpeed && !ctx.IsSlidingDownhill)
                return root.Crouching;

            return null;
        }
    }
}