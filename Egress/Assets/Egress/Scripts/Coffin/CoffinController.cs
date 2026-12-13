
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
        public override string InteractionPrompt {
            get {
                return CurrentState == _root?.Carried
                    ? "Drop Coffin"
                    : "Carry Coffin";
            }
        }

        public override bool CanInteract(in InteractionContext context) {
            if (!base.CanInteract(in context) ||
                context.ActorTransform == null ||
                _machine == null ||
                _ctx == null)
                return false;

            CoffinCarrier carrier =
                context.ActorTransform.GetComponent<CoffinCarrier>();

            if (carrier == null)
                return false;

            if (CurrentState == _root.World) {
                return carrier.CanCarry && !_ctx.CarryRequested;
            }

            if (CurrentState == _root.Carried) {
                return _ctx.IsAttached
                       && !_ctx.DropRequested
                       && _ctx.Carrier == carrier;
            }

            return false;
        }

        public override InteractionResult Interact(
            in InteractionContext context
        ) {
            if (!CanInteract(in context)) {
                return InteractionResult.Failure(
                    "The coffin cannot be interacted with right now."
                );
            }

            CoffinCarrier carrier =
                context.ActorTransform.GetComponent<CoffinCarrier>();

            if (CurrentState == _root.World) {
                if (!carrier.TryClaim(this)) {
                    return InteractionResult.Failure(
                        "The player cannot carry another coffin."
                    );
                }

                _ctx.RequestCarry(carrier);

                return InteractionResult.Success(
                    "Coffin pickup requested."
                );
            }

            if (CurrentState == _root.Carried) {
                _ctx.RequestDrop(carrier);

                return InteractionResult.Success(
                    "Coffin drop requested."
                );
            }

            return InteractionResult.Failure(
                "Invalid coffin interaction state."
            );
        }
        #endregion

        #region Public API
        public State CurrentState => _machine?.Root.Leaf();

        public Transform InteractionActor => _ctx?.Carrier != null
            ? _ctx.Carrier.transform
            : null;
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
