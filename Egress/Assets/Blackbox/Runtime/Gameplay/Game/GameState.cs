using System;
using Unity.Scripting.LifecycleManagement;

namespace Blackbox.Runtime.Gameplay.Game {
    /// <summary>
    /// Identifies a high-level game state by string id:
    /// <code>
    /// public static class MyStates {
    ///     public static readonly GameState Dialogue = new("Dialogue");
    /// }
    /// </code>
    /// Behavior (e.g. whether the state gates the simulation) is attached through
    /// <see cref="GameStateHandler.Register"/>, not baked into the type.
    /// Serializable with JsonUtility (public field). <c>default</c> is <see cref="NONE"/>.
    /// Note: values are static fields, not constants, so they cannot be used as <c>case</c> labels;
    /// use <c>if</c> or a <c>when</c> clause instead.
    /// </summary>
    [AutoStaticsCleanup]
    [Serializable]
    public struct GameState : IEquatable<GameState> {
        #region Serialized Data
        public string id;
        #endregion

        #region Built-in States
        [AutoStaticsCleanup]
        public static readonly GameState NONE = default;
        [AutoStaticsCleanup]
        public static readonly GameState Debug = new("Debug");
        [AutoStaticsCleanup]
        public static readonly GameState Loading = new("Loading");
        [AutoStaticsCleanup]
        public static readonly GameState Playing = new("Playing");
        [AutoStaticsCleanup]
        public static readonly GameState Combat = new("Combat");
        [AutoStaticsCleanup]
        public static readonly GameState GameOver = new("GameOver");
        [AutoStaticsCleanup]
        public static readonly GameState Cutscene = new("Cutscene");
        [AutoStaticsCleanup]
        public static readonly GameState Paused = new("Paused");
        [AutoStaticsCleanup]
        public static readonly GameState InUI = new("InUI");
        [AutoStaticsCleanup]
        public static readonly GameState MainMenu = new("MainMenu");
        #endregion

        #region Constructor
        public GameState(string id) {
            this.id = id;
        }
        #endregion

        #region Public API
        /// <summary>Normalized id; empty for <see cref="NONE"/>.</summary>
        public string Id => id ?? string.Empty;

        public bool IsNone => string.IsNullOrEmpty(id);
        #endregion

        #region Equality
        public bool Equals(GameState other) => Id == other.Id;
        public override bool Equals(object obj) => obj is GameState other && Equals(other);
        public override int GetHashCode() => Id.GetHashCode();

        public static bool operator ==(GameState left, GameState right) => left.Equals(right);
        public static bool operator !=(GameState left, GameState right) => !left.Equals(right);

        public override string ToString() => IsNone ? "NONE" : id;
        #endregion
    }
}