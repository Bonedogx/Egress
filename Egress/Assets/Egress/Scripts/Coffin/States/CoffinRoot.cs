using Blackbox.Runtime.StateMachines.HSM.Core;

namespace Egress.Scripts.Coffin.States {
    public class CoffinRoot : State {
        public readonly WorldState World;

        public CoffinRoot(CoffinCtx ctx) : base(null, null) {
            World = new WorldState(this, ctx);
        }

        protected override State GetInitialState() => World;
    }
    
    public class WorldState : State {
        private readonly CoffinCtx ctx;

        public WorldState(State parent, CoffinCtx ctx) : base(null, parent) {
            this.ctx = ctx;
        }
    }
}