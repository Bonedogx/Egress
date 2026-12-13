using UnityEngine;
using Egress.Scripts.Interaction.Core;

namespace Egress.Scripts.Interaction.Examples {
    public class TestInteractable : InteractableBase, IHoldInteractable {
        #region Inspector Fields
        [Header("Test Settings")]
        [SerializeField] private bool canInteract = true;
        [SerializeField] private bool canHoldInteract = true;

        [SerializeField] private string successMessage =
            "Test interaction succeeded.";
        #endregion

        #region Public API
        public override bool CanInteract(in InteractionContext context) {
            return base.CanInteract(in context) && canInteract;
        }

        public override InteractionResult Interact(
            in InteractionContext context
        ) {
            string actorName = context.Actor != null
                ? context.Actor.name
                : "Unknown Actor";

            Debug.Log(
                $"{actorName} interacted with {name}.",
                this
            );

            return InteractionResult.Success(successMessage);
        }

        public bool CanBeginHoldInteraction(
            in InteractionContext context
        ) {
            return CanInteract(in context) && canHoldInteract;
        }

        public InteractionResult BeginHoldInteraction(
            in InteractionContext context
        ) {
            string actorName = context.Actor != null
                ? context.Actor.name
                : "Unknown Actor";

            Debug.Log(
                $"{actorName} began holding {name}.",
                this
            );

            return InteractionResult.Success(
                "Test hold interaction started."
            );
        }

        public InteractionResult EndHoldInteraction(
            in InteractionContext context
        ) {
            string actorName = context.Actor != null
                ? context.Actor.name
                : "Unknown Actor";

            Debug.Log(
                $"{actorName} released {name}.",
                this
            );

            return InteractionResult.Success(
                "Test hold interaction ended."
            );
        }
        #endregion
    }
}