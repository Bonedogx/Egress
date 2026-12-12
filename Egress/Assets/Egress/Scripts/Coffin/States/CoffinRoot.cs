using Blackbox.Runtime.StateMachines.HSM.Core;

namespace Egress.Scripts.Coffin.States {
    public class CoffinRoot : State {
        public readonly WorldState World;
        public readonly InteractionAcceptedState InteractionAccepted;

        public CoffinRoot(CoffinCtx ctx) : base(null, null) {
            World = new WorldState(this, ctx);
            InteractionAccepted = new InteractionAcceptedState(this, ctx);
        }

        protected override State GetInitialState() => World;
    }

    public class WorldState : State {
        private readonly CoffinRoot root;
        private readonly CoffinCtx ctx;

        public WorldState(CoffinRoot root, CoffinCtx ctx) : base(null, root) {
            this.root = root;
            this.ctx = ctx;
        }

        protected override State GetTransition() {
            return ctx.InteractionRequested
                ? root.InteractionAccepted
                : null;
        }
    }

    public class InteractionAcceptedState : State {
        private readonly CoffinCtx ctx;

        public InteractionAcceptedState(CoffinRoot root, CoffinCtx ctx)
            : base(null, root) {
            this.ctx = ctx;
        }

        protected override void OnEnter() {
            ctx.ConsumeInteractionRequest();
        }
    }
}