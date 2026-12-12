
using Blackbox.Core.Attributes;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Coffin.States;
using Egress.Scripts.Interaction.Core;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(CoffinMotor))]
    public class CoffinController : InteractableBase {
        #region Inspector Fields
        [Header("Debug")]
        [SerializeField, ReadOnly] private string currentState;
        #endregion

        #region Private Fields
        private CoffinCtx _ctx;
        private CoffinRoot _root;
        private StateMachine _machine;
        private State _lastLeaf;
        #endregion

        #region Unity Lifecycle
        private void Awake() {
            CoffinMotor motor = GetComponent<CoffinMotor>();

            _ctx = new CoffinCtx(this, motor);

            _root = new CoffinRoot(_ctx);
            _machine = new StateMachineBuilder(_root).Build();
        }

        private void Start() {
            _machine.Start();
            UpdateDebugState();
        }

        private void FixedUpdate() {
            _machine.Tick(Time.fixedDeltaTime);
            UpdateDebugState();
        }
        #endregion

        #region Interaction API
        public override bool CanInteract(in InteractionContext context) {
            return base.CanInteract(in context)
                   && context.ActorTransform != null
                   && _machine != null
                   && CurrentState == _root.World
                   && !_ctx.InteractionRequested;
        }

        public override InteractionResult Interact(
            in InteractionContext context
        ) {
            if (!CanInteract(in context)) {
                return InteractionResult.Failure(
                    "The coffin cannot be interacted with right now."
                );
            }

            _ctx.RequestInteraction(context.ActorTransform);

            return InteractionResult.Success(
                "Coffin interaction accepted."
            );
        }
        #endregion

        #region Public API
        public State CurrentState => _machine?.Root.Leaf();

        public Transform InteractionActor => _ctx?.InteractionActor;
        #endregion

        #region Debug
        private void UpdateDebugState() {
            State leaf = _machine.Root.Leaf();

            if (leaf == _lastLeaf)
                return;

            _lastLeaf = leaf;

            string path = string.Empty;

            foreach (State state in leaf.PathToRoot()) {
                string name = state.GetType().Name.Replace("State", string.Empty);

                path = path.Length == 0
                    ? name
                    : name + " > " + path;
            }

            currentState = path;
        }
        #endregion
    }
}
