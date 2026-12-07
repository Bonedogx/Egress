using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class CrouchingState : State {
        private readonly PlayerCtx _ctx;

        private GroundedState Grounded => (GroundedState)Parent;

        public CrouchingState(
            PlayerCtx context,
            GroundedState parent
        ) : base(null, parent) {
            _ctx = context;
        }

        protected override State GetTransition() {
            // Remain crouched while the input is held.
            if (_ctx.CrouchHeld)
                return null;

            // Try to stand. This may fail if there is
            // insufficient clearance overhead.
            if (!_ctx.Motor.TrySetCrouched(false))
                return null;

            return _ctx.MoveInput.sqrMagnitude > 0.0001f
                ? Grounded.Moving
                : Grounded.Idle;
        }
    }
}