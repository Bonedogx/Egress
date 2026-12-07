using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class IdleState : State {
        private readonly PlayerCtx _ctx;

        private GroundedState Grounded => (GroundedState)Parent;

        public IdleState(
            PlayerCtx context,
            GroundedState parent
        ) : base(null, parent) {
            _ctx = context;
        }

        protected override State GetTransition() {
            if (_ctx.MoveInput.sqrMagnitude > 0.0001f) {
                return Grounded.Moving;
            }

            return null;
        }
    }
}