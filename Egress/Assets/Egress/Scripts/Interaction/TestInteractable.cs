using UnityEngine;
using Egress.Scripts.Interaction.Core;

namespace Egress.Scripts.Interaction.Examples {
    public class TestInteractable : InteractableBase {
        #region Inspector Fields
        [Header("Test Settings")]
        [SerializeField] private bool canInteract = true;
        [SerializeField] private string successMessage =
            "Test interaction succeeded.";
        #endregion

        #region Public API
        public override bool CanInteract(in InteractionContext context) {
            return base.CanInteract(in context) && canInteract;
        }

        public override InteractionResult Interact(in InteractionContext context) {
            string actorName = context.Actor != null
                ? context.Actor.name
                : "Unknown Actor";

            Debug.Log(
                $"{actorName} interacted with {name}.",
                this
            );

            return InteractionResult.Success(successMessage);
        }
        #endregion
    }
}