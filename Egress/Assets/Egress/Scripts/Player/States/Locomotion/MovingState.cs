using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class MovingState : State {
        private readonly PlayerCtx _ctx;

        private GroundedState Grounded => (GroundedState)Parent;

        public MovingState(
            PlayerCtx context,
            GroundedState parent
        ) : base(null, parent) {
            _ctx = context;
        }

        protected override State GetTransition() {
            if (_ctx.MoveInput.sqrMagnitude <= 0.0001f) {
                return Grounded.Idle;
            }

            return null;
        }
    }
}