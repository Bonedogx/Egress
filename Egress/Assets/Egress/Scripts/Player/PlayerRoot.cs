using Blackbox.HSM.Core;

namespace Egress.Scripts.Player {
    public class PlayerRoot : State {
        public readonly PlayerCtx ctx;
        public readonly Grounded Grounded;
        public PlayerRoot(PlayerCtx ctx, StateMachine machine, State parent = null) : base(machine, parent) {
            this.ctx = ctx;
            Grounded = new Grounded(ctx, machine, this);
        }
    }

    public class Grounded : State {
        public readonly PlayerCtx ctx;
        public Grounded(PlayerCtx ctx, StateMachine machine, State parent = null) : base(machine, parent) {
            this.ctx = ctx;
            
        }
    }

    public class Idle : State {
        public Idle(StateMachine machine, State parent ) : base(machine, parent) {
        }
    }

    public class Walking : State {
        public Walking(StateMachine machine, State parent ) : base(machine, parent) {
        }
    }

    public class Sprinting : State {
        public Sprinting(StateMachine machine, State parent ) : base(machine, parent) {
        }
    }
}