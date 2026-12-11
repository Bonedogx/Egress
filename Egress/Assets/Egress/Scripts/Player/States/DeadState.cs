using Blackbox.Runtime.Services.EventBus;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class DeadState : State {
        private readonly PlayerCtx ctx;

        public DeadState(State parent, PlayerCtx ctx) : base(null, parent) {
            this.ctx = ctx;
        }

        protected override void OnUpdate(float deltaTime) => ctx.Motor.Brake(deltaTime);

        protected override void OnEnter() {
            EventBus<PlayerEvents.PlayerEvents.PlayerDiedEvent>.Raise(new PlayerEvents.PlayerEvents.PlayerDiedEvent());
        }
    }
}