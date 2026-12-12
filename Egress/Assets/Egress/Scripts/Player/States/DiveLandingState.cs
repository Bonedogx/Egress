// using Blackbox.Runtime.StateMachines.HSM.Core;
// using Egress.Scripts.Player.Controller;
//
// namespace Egress.Scripts.Player.States {
//     public class DiveLandingState : State {
//         private readonly PlayerCtx ctx;
//         private readonly PlayerRoot root;
//
//         public DiveLandingState(State parent, PlayerCtx ctx, PlayerRoot root) : base(null, parent) {
//             this.ctx = ctx;
//             this.root = root;
//         }
//
//         protected override void OnEnter() {
//             ctx.DiveLandPending = false;
//             ctx.SetProneHeight();
//             ctx.DiveRecoveryTimer.Start();
//         }
//
//         protected override void OnExit() => ctx.DiveRecoveryTimer.Stop(); // safe to repeat
//
//         protected override void OnUpdate(float deltaTime) =>
//             ctx.Motor.Brake(deltaTime, ctx.Data.diveSkidDeceleration);
//
//         protected override State GetTransition() {
//             if (ctx.WantsMantle) return root.Mantling;
//
//             // Stuck until the recovery ends AND there is room to get up.
//             if (ctx.DiveRecoveryTimer.isRunning || !ctx.HasHeadClearance) return null;
//
//             if (ctx.CrouchHeld) return root.Crouching;
//             return ctx.WantsToSprint ? root.Sprinting : root.Walking;
//         }
//     }
// }