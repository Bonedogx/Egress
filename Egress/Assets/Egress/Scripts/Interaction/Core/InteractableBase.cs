using UnityEngine;

namespace Egress.Scripts.Interaction.Core {
    public abstract class InteractableBase : MonoBehaviour, IInteractable {
        #region Inspector Fields
        [Header("Interaction")]
        [SerializeField] private string interactionPrompt = "Interact";
        [SerializeField] private Transform interactionPoint;
        #endregion

        #region Properties
        public virtual string InteractionPrompt => interactionPrompt;

        public Transform InteractionPoint =>
            interactionPoint != null ? interactionPoint : transform;
        #endregion

        #region Public API
        public virtual bool CanInteract(in InteractionContext context) {
            return isActiveAndEnabled;
        }

        public abstract InteractionResult Interact(
            in InteractionContext context
        );
        #endregion

        #region Protected API
        protected void SetInteractionPrompt(string prompt) {
            interactionPrompt = prompt;
        }
        #endregion
    }
}