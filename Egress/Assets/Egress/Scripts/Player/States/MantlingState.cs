using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class MantlingState : State {
        private readonly PlayerCtx ctx;
        private readonly PlayerRoot root;
        private MantlePath _path;
        private float _elapsed;

        public MantlingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
            this.ctx = ctx;
            this.root = root;
        }

        protected override void OnEnter() {
            ctx.JumpBuffer.Consume();
            ctx.DiveLandPending = false; // a dive that ends in a mantle must not skid on the next landing
            ctx.SetCrouchHeight();
            _elapsed = 0f;

            // The ledge could have gone away while the transition was pending: just finish at once.
            if (!ctx.Ledge.Found) {
                _elapsed = ctx.Data.mantleDuration;
                return;
            }

            _path = new MantlePath(ctx.Rigidbody.position, ctx.Ledge.StandPosition, ctx.Data.mantleRiseFraction);
        }

        protected override void OnUpdate(float deltaTime) {
            if (_elapsed >= ctx.Data.mantleDuration) return;

            _elapsed += deltaTime;
            ctx.Motor.MoveTo(_path.Evaluate(_elapsed / ctx.Data.mantleDuration), deltaTime);
        }

        protected override State GetTransition() {
            if (_elapsed < ctx.Data.mantleDuration) return null;
            return ctx.WantsToSprint ? root.Sprinting : root.Walking;
        }
    }
}