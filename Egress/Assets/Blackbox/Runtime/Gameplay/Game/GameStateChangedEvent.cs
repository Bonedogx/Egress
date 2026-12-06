using Blackbox.Runtime.Services.EventBus;

namespace Blackbox.Runtime.Gameplay.Game {
    /// <summary>
    /// Raised via Event Bus whenever GameStateHandler.ChangedState succeeds
    /// </summary>
    public readonly struct GameStateChangedEvent : IEvent {
        #region Fields

        public readonly GameState PreviousState;
        public readonly GameState NewState;

        #endregion
        
        #region Constructors
        public GameStateChangedEvent(GameState previousState, GameState newState) {
            PreviousState = previousState;
            NewState = newState;
        }
        #endregion
    }
}