using Blackbox.Core.Attributes;
using Blackbox.Runtime.StateMachines.HSM.Core;
using Egress.Scripts.Coffin.States;
using Egress.Scripts.Interaction.Core;
using UnityEngine;

namespace Egress.Scripts.Coffin {
    [RequireComponent(typeof(CoffinMotor))]
    public class CoffinController : InteractableBase, IHoldInteractable {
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
                if (CurrentState == _root?.Carried)
                    return "Drop Coffin";

                if (CurrentState == _root?.World)
                    return "Carry Coffin / Hold to Drag";

                return "Coffin Unavailable";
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
                return carrier.CanCarry &&
                       !_ctx.CarryRequested &&
                       !_ctx.DragRequested;
            }

            if (CurrentState == _root.Carried) {
                return _ctx.IsAttached &&
                       !_ctx.DropRequested &&
                       _ctx.Carrier == carrier;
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

        public bool CanBeginHoldInteraction(
            in InteractionContext context
        ) {
            return CurrentState == _root?.World &&
                   CanInteract(in context);
        }

        public InteractionResult BeginHoldInteraction(
            in InteractionContext context
        ) {
            if (!CanBeginHoldInteraction(in context)) {
                return InteractionResult.Failure(
                    "The coffin cannot be dragged right now."
                );
            }

            CoffinCarrier carrier =
                context.ActorTransform.GetComponent<CoffinCarrier>();

            if (!carrier.TryClaim(this)) {
                return InteractionResult.Failure(
                    "The player cannot transport another coffin."
                );
            }

            _ctx.RequestDrag(carrier);

            return InteractionResult.Success(
                "Coffin dragging requested."
            );
        }

        public InteractionResult EndHoldInteraction(
            in InteractionContext context
        ) {
            if (context.ActorTransform == null) {
                return InteractionResult.Failure(
                    "The interaction actor is no longer available."
                );
            }

            CoffinCarrier carrier =
                context.ActorTransform.GetComponent<CoffinCarrier>();

            bool dragPending = _ctx != null && _ctx.DragRequested;
            bool isDragging = CurrentState == _root?.Dragging;

            if (carrier == null ||
                _ctx == null ||
                _ctx.Carrier != carrier ||
                (!dragPending && !isDragging)) {
                return InteractionResult.Failure(
                    "This coffin is not being dragged by this player."
                );
            }

            _ctx.RequestStopDragging(carrier);

            return InteractionResult.Success(
                "Coffin tether release requested."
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