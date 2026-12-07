using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public abstract class PlayerLocomotionState : State {
        protected PlayerCtx Context { get; }

        protected float StateElapsedTime =>
            Context.StateTimer.GetTime();

        protected PlayerLocomotionState(
            PlayerCtx context,
            State parent
        ) : base(null, parent) {
            Context = context;
        }

        protected override void OnEnter() {
            Context.StartStateTimer();
            OnLocomotionEnter();
        }

        protected override void OnExit() {
            OnLocomotionExit();
            Context.StopStateTimer();
        }

        protected virtual void OnLocomotionEnter() { }

        protected virtual void OnLocomotionExit() { }
    }
}