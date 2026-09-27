using Blackbox.HSM.Core;
using UnityEngine;

namespace Egress.Scripts.Player {
    public class PlayerRoot : State {
        public readonly Locomotion Locomotion;

        public PlayerRoot(PlayerCtx ctx, StateMachine machine, State parent = null) : base(machine, parent) {
            Locomotion = new Locomotion(ctx, machine, this);
        }

        protected override State GetInitialState() => Locomotion;
    }

    public class Locomotion : State {
        private readonly PlayerCtx ctx;
        public readonly Grounded Grounded;
        public readonly Airborne Airborne;

        public Locomotion(PlayerCtx ctx, StateMachine machine, State parent) : base(machine, parent) {
            this.ctx = ctx;
            Grounded = new Grounded(ctx, machine, this);
            Airborne = new Airborne(ctx, machine, this);
        }

        protected override State GetInitialState() => Grounded;

        protected override State GetTransition() {
            bool jumpRequested = ctx.Data.JumpBuffer.HasBuffer;

            if (ActiveChild == Grounded)
                return (jumpRequested || !ctx.IsGrounded) ? Airborne : null;

            return ctx.IsGrounded ? Grounded : null;
        }
    }

    public class Grounded : State {
        private readonly PlayerCtx ctx;
        public readonly Idle Idle;
        public readonly Walk Walk;
        public readonly Run Run;

        private static readonly int VelocityZHash = Animator.StringToHash("Velocity Z");
        private static readonly int VelocityXHash = Animator.StringToHash("Velocity X");

        public Grounded(PlayerCtx ctx, StateMachine machine, State parent) : base(machine, parent) {
            this.ctx = ctx;
            Idle = new Idle(machine, this);
            Walk = new Walk(machine, this);
            Run = new Run(machine, this);
        }

        protected override State GetInitialState() => Idle;

        protected override State GetTransition() {
            bool hasMoveInput = ctx.MoveInput.sqrMagnitude > 0.01f;

            if (!hasMoveInput) return ActiveChild == Idle ? null : Idle;
            if (ctx.SprintHeld) return ActiveChild == Run ? null : Run;
            return ActiveChild == Walk ? null : Walk;
        }

        protected override void OnUpdate(float deltaTime) {
            float targetForward = ActiveChild switch {
                Run _ => ctx.Data.AnimRunVelocity,
                Walk _ => ctx.Data.AnimWalkVelocity,
                _ => 0f
            };

            ctx.Animator.SetFloat(VelocityZHash, targetForward, 0.1f, deltaTime);
            ctx.Animator.SetFloat(VelocityXHash, 0f, 0.1f, deltaTime);
        }
    }

    public class Idle : State {
        public Idle(StateMachine machine, State parent) : base(machine, parent) { }
    }

    public class Walk : State {
        public Walk(StateMachine machine, State parent) : base(machine, parent) { }
    }

    public class Run : State {
        public Run(StateMachine machine, State parent) : base(machine, parent) { }
    }

    public class Airborne : State {
        private readonly PlayerCtx ctx;
        public readonly Jump Jump;
        public readonly Fall Fall;
        public readonly Glide Glide;

        public Airborne(PlayerCtx ctx, StateMachine machine, State parent) : base(machine, parent) {
            this.ctx = ctx;
            Jump = new Jump(ctx, machine, this);
            Fall = new Fall(machine, this);
            Glide = new Glide(machine, this);
        }
        
        protected override State GetInitialState() =>
            ctx.Data.JumpBuffer.TryConsume() ? Jump : Fall;
    }

    public class Jump : State {
        private readonly PlayerCtx ctx;

        public Jump(PlayerCtx ctx, StateMachine machine, State parent) : base(machine, parent) {
            this.ctx = ctx;
        }

        protected override void OnEnter() {
            Vector3 v = ctx.Rb.linearVelocity; 
            v.y = ctx.Data.JumpForce;
            ctx.Rb.linearVelocity = v;
        }

        protected override State GetTransition() =>
            ctx.Rb.linearVelocity.y <= 0f ? (State)((Airborne)Parent).Fall : null;
    }

    public class Fall : State {
        public Fall(StateMachine machine, State parent) : base(machine, parent) { }
    }

    public class Glide : State {
        public Glide(StateMachine machine, State parent) : base(machine, parent) { }
        // TODO: wire once Traversal input (OnGlideEvent/OnGlideCancelledEvent) is exposed on PlayerCtx
    }
}