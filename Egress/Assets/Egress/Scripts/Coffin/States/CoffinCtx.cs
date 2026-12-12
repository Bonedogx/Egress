using UnityEngine;

namespace Egress.Scripts.Coffin.States {
    public class CoffinCtx {
        #region References
        public readonly CoffinController Controller;
        public readonly CoffinMotor Motor;
        #endregion

        #region Interaction
        public Transform InteractionActor { get; private set; }
        public bool InteractionRequested { get; private set; }

        public void RequestInteraction(Transform actor) {
            if (actor == null)
                return;

            InteractionActor = actor;
            InteractionRequested = true;
        }

        public void ConsumeInteractionRequest() {
            InteractionRequested = false;
        }

        public void ClearInteractionActor() {
            InteractionActor = null;
        }
        #endregion

        #region Constructor
        public CoffinCtx(CoffinController controller, CoffinMotor motor) {
            Controller = controller;
            Motor = motor;
        }
        #endregion
    }
}