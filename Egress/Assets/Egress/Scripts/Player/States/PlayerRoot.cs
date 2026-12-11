using Blackbox.Runtime.Movement.MantleSystem;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States {
    public class PlayerRoot : State {
        public readonly AliveState Alive;
        public readonly DeadState Dead;

        public GroundedState Grounded => Alive.Grounded;
        public WalkingState Walking => Grounded.Walking;
        public SprintingState Sprinting => Grounded.Sprinting;
        public CrouchingState Crouching => Grounded.Crouching;
        public SlidingState Sliding => Grounded.Sliding;
        public MantlingState Mantling => Grounded.Mantling;

        public AirborneState Airborne => Alive.Airborne;
        public FallingState Falling => Airborne.Falling;
        public JumpingState Jumping => Airborne.Jumping;
        public DivingState Diving => Airborne.Diving;

        public PlayerRoot(PlayerCtx ctx) : base(null, null) {
            Alive = new AliveState(this, ctx, this);
            Dead = new DeadState(this, ctx);
        }

        protected override State GetInitialState() => Alive;
    }
}