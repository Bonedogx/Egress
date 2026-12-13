namespace Egress.Scripts.Interaction.Core {
    public interface IHoldInteractable : IInteractable {
        bool CanBeginHoldInteraction(in InteractionContext context);

        InteractionResult BeginHoldInteraction(
            in InteractionContext context
        );

        InteractionResult EndHoldInteraction(
            in InteractionContext context
        );
    }
}