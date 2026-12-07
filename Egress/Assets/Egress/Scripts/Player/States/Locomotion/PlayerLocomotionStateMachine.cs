using System;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class PlayerLocomotionStateMachine {
        private readonly StateMachine _machine;

        public PlayerRootState Root { get; }
        public State ActiveState => Root.Leaf();

        public PlayerLocomotionStateMachine(PlayerCtx context) {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            if (context.Motor == null)
                throw new ArgumentException(
                    "PlayerCtx must have a motor assigned before building its state machine."
                );

            Root = new PlayerRootState(context);

            _machine = new StateMachineBuilder(Root).Build();
        }

        public void Tick(float deltaTime) {
            _machine.Tick(deltaTime);
        }
    }
}