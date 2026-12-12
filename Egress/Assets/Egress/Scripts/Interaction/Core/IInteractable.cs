using UnityEngine;

namespace Egress.Scripts.Interaction.Core {
    public interface IInteractable {
        string InteractionPrompt { get; }
        Transform InteractionPoint { get; }

        bool CanInteract(in InteractionContext context);

        InteractionResult Interact(in InteractionContext context);
    }
}