using Blackbox.Core.Logger;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.Graphs;
using UnityEngine;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    /// <summary>
    /// MonoBehaviour host for a compiled state machine. Mirrors
    /// <see cref="Blackbox.Runtime.AI.BehaviourTree.Graphs.BehaviourTreeAgent"/>:
    /// it owns its own Blackboard, compiles the assigned graph on Awake
    /// and ticks the machine every frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StateMachineAgent : MonoBehaviour {
        [Header("Behavior")] [SerializeField]
        private AIGraphAsset graphAsset;

        [Header("Blackboard")] [SerializeField]
        private BlackboardData initialBlackboard;

        private StateMachineRuntime runtime;
        private Blackboard blackboard;

        public AIGraphAsset GraphAsset => graphAsset;
        public Blackboard Blackboard => blackboard;
        public StateMachineRuntime Machine => runtime;

        public bool IsRunning => runtime != null;
        public string CurrentStateName => runtime?.CurrentState?.Name;

        private void Awake() {
            Rebuild();
        }

        private void Update() {
            Tick();
        }

        public bool Rebuild() {
            runtime = null;

            if (graphAsset == null) {
                CustomLogger.Log(
                    true,
                    $"[{name}] No State Machine graph assigned.");

                return false;
            }

            blackboard = new Blackboard();

            if (initialBlackboard != null) {
                initialBlackboard.SetValuesOnBlackboard(
                    blackboard);
            }

            StateMachineBuildContext context = new(
                gameObject,
                blackboard);

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(
                    graphAsset,
                    context);

            if (!result.Succeeded) {
                foreach (string error in result.Errors) {
                    CustomLogger.Log(
                        true,
                        $"[{name}] State Machine compilation error: {error}");
                }

                return false;
            }

            runtime = result.Machine;
            runtime.Start();

            CustomLogger.Log(
                true,
                $"[{name}] State Machine compiled successfully. " +
                $"Initial state: {runtime.CurrentState.Name}");

            return true;
        }

        public void Tick() {
            runtime?.Tick();
        }

        public void Stop() {
            runtime = null;
        }
    }
}
