namespace Blackbox.Runtime.Gameplay.Game {
    /// <summary>
    /// Data describing how a <see cref="GameState"/> behaves. Registered per state through
    /// <see cref="GameStateHandler.Register"/>. Add new traits here as needs appear.
    /// </summary>
    public readonly struct GameStateTraits {
        /// <summary>
        /// While this state is current, the action queue only runs actions that bypass pause
        /// (Paused / InUI style states).
        /// </summary>
        public readonly bool GatesSimulation;

        public GameStateTraits(bool gatesSimulation = false) {
            GatesSimulation = gatesSimulation;
        }
    }
}