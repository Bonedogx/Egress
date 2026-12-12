using Egress.Scripts.Interaction.Core;
using Blackbox.Runtime.Services.EventBus;

namespace Egress.Scripts.Interaction.Events {
    public readonly struct InteractionTargetChangedEvent : IEvent {
        public readonly Interactor Interactor;
        public readonly IInteractable PreviousTarget;
        public readonly IInteractable CurrentTarget;

        public InteractionTargetChangedEvent(Interactor interactor, IInteractable previousTarget, IInteractable currentTarget) {
            Interactor = interactor;
            PreviousTarget = previousTarget;
            CurrentTarget = currentTarget;
        }
    }
    
    public readonly struct InteractionResolvedEvent : IEvent {
        public readonly Interactor Interactor;
        public readonly IInteractable Target;
        public readonly InteractionResult Result;

        public InteractionResolvedEvent(
            Interactor interactor,
            IInteractable target,
            InteractionResult result
        ) {
            Interactor = interactor;
            Target = target;
            Result = result;
        }
    }
}