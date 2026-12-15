using Blackbox.Core.Logger;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.Graphs;
using UnityEngine;

namespace Blackbox.Runtime.AI.BehaviourTree.Graphs {
    [DisallowMultipleComponent]
    public sealed class BehaviourTreeAgent : MonoBehaviour {
        [Header("Behavior")] [SerializeField] private AIGraphAsset graphAsset;

        [Header("Blackboard")] [SerializeField]
        private BlackboardData initialBlackboard;

        private BehaviourTree runtimeTree;
        private Blackboard.Blackboard blackboard;

        public AIGraphAsset GraphAsset => graphAsset;
        public Blackboard.Blackboard Blackboard => blackboard;

        public Node.Status LastStatus { get; private set; }

        public bool IsRunning => runtimeTree != null;

        private void Awake() {
            Rebuild();
        }

        private void Update() {
            Tick();
        }

        public bool Rebuild() {
            runtimeTree = null;
            LastStatus = Node.Status.Failure;

            if (graphAsset == null) {
                CustomLogger.Log(
                    true,
                    $"[{name}] No Behavior Tree graph assigned.");

                return false;
            }

            // Every agent receives its own Blackboard.

            blackboard = new Blackboard.Blackboard();

            if (initialBlackboard != null) {
                initialBlackboard.SetValuesOnBlackboard(
                    blackboard);
            }

            BehaviourTreeBuildContext context = new(
                gameObject,
                blackboard);

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(
                    graphAsset,
                    context);

            if (!result.Succeeded) {
                foreach (string error in result.Errors) {
                    CustomLogger.Log(true, $"[{name}] Behavior Tree compilation error: {error}");
                }

                return false;
            }

            runtimeTree = result.Tree;

            CustomLogger.Log(true, $"[{name}] Behavior Tree compiled successfully.");

            return true;
        }

        public Node.Status Tick() {
            if (runtimeTree == null)
                return Node.Status.Failure;

            LastStatus = runtimeTree.Process();

            return LastStatus;
        }

        public void Stop() {
            runtimeTree?.Reset();
            runtimeTree = null;

            LastStatus = Node.Status.Failure;
        }
    }
}