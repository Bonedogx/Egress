using System;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Player.Controller;

namespace Egress.Scripts.Player.States.Locomotion {
    public sealed class PlayerLocomotionStateMachine {
        private readonly StateMachine _machine;
        private State _lastActiveState;

        public PlayerRootState Root { get; }
        public State ActiveState => Root.Leaf();

        public event Action<State, State> OnActiveStateChanged;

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

            State currentState = ActiveState;

            if (currentState == _lastActiveState)
                return;

            State previousState = _lastActiveState;
            _lastActiveState = currentState;

            OnActiveStateChanged?.Invoke(
                previousState,
                currentState
            );
        }
    }
}