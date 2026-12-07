
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class GroundedState : State {
        private readonly PlayerCtx _ctx;

        public readonly IdleState Idle;
        public readonly MovingState Moving;
        public readonly SprintingState Sprinting;
        public readonly CrouchingState Crouching;

        private PlayerRootState Root => (PlayerRootState)Parent;

        public GroundedState(
            PlayerCtx context,
            PlayerRootState parent
        ) : base(null, parent) {
            _ctx = context;

            Idle = new IdleState(context, this);
            Moving = new MovingState(context, this);
            Sprinting = new SprintingState(context, this);
            Crouching = new CrouchingState(context, this);
        }

        protected override State GetInitialState() {
            if (_ctx.IsCrouching)
                return Crouching;

            return GetMovementState();
        }

        /// <summary>
        /// Selects the appropriate grounded movement state
        /// based on current input.
        /// </summary>
        public State GetMovementState() {
            bool hasMovement =
                _ctx.MoveInput.sqrMagnitude > 0.0001f;

            if (!hasMovement)
                return Idle;

            return _ctx.SprintHeld
                ? Sprinting
                : Moving;
        }

        protected override State GetTransition() {
            // Leaving the ground.
            if (!_ctx.Motor.State.IsGrounded || _ctx.IsJumping) {
                if (!_ctx.CrouchHeld)
                    _ctx.Motor.TrySetCrouched(false);

                return Root.Airborne;
            }

            // Jumping requires enough room to stand.
            if (_ctx.JumpBuffer.HasBuffer) {
                bool canJumpFromCurrentStance =
                    !_ctx.IsCrouching ||
                    _ctx.Motor.TrySetCrouched(false);

                if (canJumpFromCurrentStance &&
                    _ctx.Motor.TryJump()) {

                    _ctx.JumpBuffer.Consume();
                    return Root.Airborne;
                }
            }

            return null;
        }
    }
}
