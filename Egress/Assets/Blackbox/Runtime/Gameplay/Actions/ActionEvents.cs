using Blackbox.Runtime.Services.EventBus;

namespace Blackbox.Runtime.Gameplay.Actions {
    public enum ActionResult { Completed, Rejected, Failed, Cancelled }

    /// <summary>Raised when an action is accepted into the queue.</summary>
    public readonly struct ActionEnqueuedEvent : IEvent {
        public readonly long Sequence;
        public readonly string ActionType;
        public readonly string ActorId;
        public readonly int Priority;

        public ActionEnqueuedEvent(IGameAction action) {
            Sequence = action.Sequence;
            ActionType = action.ActionType;
            ActorId = action.ActorId;
            Priority = action.Priority;
        }
    }

    /// <summary>
    /// Raised when an action begins executing. Views listen to this, play their animation, then call
    /// <see cref="ActionQueueRunner.SignalViewComplete"/> with <see cref="Sequence"/>.
    /// </summary>
    public readonly struct ActionStartedEvent : IEvent {
        public readonly long Sequence;
        public readonly string ActionType;
        public readonly string ActorId;
        /// <summary>The live action, so views can read its payload.</summary>
        public readonly IGameAction Action;

        public ActionStartedEvent(IGameAction action) {
            Sequence = action.Sequence;
            ActionType = action.ActionType;
            ActorId = action.ActorId;
            Action = action;
        }
    }

    /// <summary>Raised exactly once per action with its final outcome.</summary>
    public readonly struct ActionCompletedEvent : IEvent {
        public readonly long Sequence;
        public readonly string ActionType;
        public readonly string ActorId;
        public readonly ActionResult Result;

        public ActionCompletedEvent(IGameAction action, ActionResult result) {
            Sequence = action.Sequence;
            ActionType = action.ActionType;
            ActorId = action.ActorId;
            Result = result;
        }
    }
}