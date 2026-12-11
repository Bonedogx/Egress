using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class FallingState : State {
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;

        public FallingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
        }

        protected override void OnEnter() => ctx.SetStandHeight();
        protected override void OnUpdate(float deltaTime) => ctx.Motor.Air(deltaTime);

        protected override State GetTransition() {
            if (ctx.WantsMantle) return root.Grounded; // Grounded.GetInitialState picks Mantling
            if (ctx.WantsDive) return root.Diving;

            // Coyote jump: a buffered press while the coyote window is still open.
            if (ctx.JumpBuffer.HasBuffer && ctx.CoyoteTimer.isRunning) return root.Jumping;
            return null;
        }
    }
}