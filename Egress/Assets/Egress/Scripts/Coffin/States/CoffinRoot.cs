using Blackbox.Runtime.StateMachines.HSM.Core;

namespace Egress.Scripts.Coffin.States {
    public class CoffinRoot : State {
        public readonly WorldState World;
        public readonly CarriedState Carried;

        public CoffinRoot(CoffinCtx ctx) : base(null, null) {
            World = new WorldState(this, ctx);
            Carried = new CarriedState(this, ctx);
        }

        protected override State GetInitialState() => World;
    }

    public class WorldState : State {
        private readonly CoffinRoot root;
        private readonly CoffinCtx ctx;

        public WorldState(CoffinRoot root, CoffinCtx ctx)
            : base(null, root) {
            this.root = root;
            this.ctx = ctx;
        }

        protected override State GetTransition() {
            return ctx.CarryRequested ? root.Carried : null;
        }
    }

    public class CarriedState : State {
        private readonly CoffinRoot root;
        private readonly CoffinCtx ctx;

        public CarriedState(CoffinRoot root, CoffinCtx ctx)
            : base(null, root) {
            this.root = root;
            this.ctx = ctx;
        }

        protected override void OnEnter() {
            ctx.ConsumeCarryRequest();

            bool attached = ctx.Motor.AttachTo(ctx.Carrier);
            ctx.SetAttached(attached);
        }

        protected override State GetTransition() {
            return !ctx.IsAttached || ctx.DropRequested
                ? root.World
                : null;
        }

        protected override void OnExit() {
            ctx.ConsumeDropRequest();

            if (ctx.IsAttached)
                ctx.Motor.DetachFromCarrier(ctx.Carrier);

            if (ctx.Carrier != null)
                ctx.Carrier.Release(ctx.Controller);

            ctx.ClearCarrier();
        }
    }
}