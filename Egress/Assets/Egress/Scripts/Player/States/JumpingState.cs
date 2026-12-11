using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class JumpingState : State {
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;
        private bool _cutDone;

        public JumpingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
        }

        protected override void OnEnter() {
            _cutDone = false;
            ctx.SetStandHeight();
            ctx.JumpBuffer.Consume();
            ctx.CoyoteTimer.Stop();
            ctx.Motor.Jump();
        }

        protected override void OnUpdate(float deltaTime) {
            // Variable jump height (once per jump).
            if (!_cutDone && !ctx.JumpHeld) {
                _cutDone = true;
                ctx.Motor.CutJump();
            }

            ctx.Motor.Air(deltaTime);
        }

        protected override State GetTransition() {
            if (ctx.WantsMantle) return root.Grounded; // Grounded.GetInitialState picks Mantling
            if (ctx.WantsDive) return root.Diving;
            return ctx.Velocity.y <= 0f ? root.Falling : null;
        }
    }
}