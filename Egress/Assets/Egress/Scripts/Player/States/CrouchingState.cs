using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class CrouchingState : State {
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public CrouchingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
        }

        protected override void OnEnter() {
            ctx.SetCrouchHeight();
        }

        protected override void OnExit() {
            ctx.SetStandHeight();
        }

        protected override void OnUpdate(float deltaTime) => ctx.Motor.Crouch(deltaTime);

        protected override State GetTransition() {
            if (ctx.WantsMantle) return root.Mantling;

            // Stay low until crouch is released AND there is room to stand.
            if (!ctx.CrouchHeld && ctx.HasHeadClearance)
                return ctx.WantsToSprint ? root.Sprinting : root.Walking;
            return null;
        }
    }
}