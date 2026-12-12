// using Blackbox.Runtime.StateMachines.HSM.Core;
// using Egress.Scripts.Player.Controller;
//
// namespace Egress.Scripts.Player.States {
//     public class DivingState : State {
//         private readonly PlayerCtx ctx;
//
//         public DivingState(State parent, PlayerCtx ctx) : base(null, parent) {
//             this.ctx = ctx;
//         }
//
//         protected override void OnEnter() {
//             ctx.SetCrouchHeight();
//             ctx.CrouchBuffer.Consume();   // this press has been used up
//             ctx.DiveLandPending = true;   // read by Grounded.GetInitialState when we land
//             ctx.Motor.StartDive();
//         }
//
//         protected override void OnUpdate(float deltaTime) => ctx.Motor.Air(deltaTime, ctx.Data.diveAirControl);
//     }
// }