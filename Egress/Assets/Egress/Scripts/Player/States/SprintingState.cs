using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class SprintingState : State {
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public SprintingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
        }

        protected override void OnEnter() {
            ctx.SetStandHeight();
        }

        protected override void OnUpdate(float deltaTime) => ctx.Motor.Sprint(deltaTime);

        protected override State GetTransition() {
            if (ctx.WantsMantle) return root.Mantling;
            if (ctx.WantsSlide) return root.Sliding;
            if (ctx.CrouchHeld) return root.Crouching;
            if (!ctx.WantsToSprint) return root.Walking;
            return null;
        }
    }
}