using System;
using System.Collections.Generic;
using Blackbox.Core.Logger;
using Blackbox.Runtime.Services.EventBus;
using Unity.Scripting.LifecycleManagement;

namespace Blackbox.Runtime.Gameplay.Game {
    /// <summary>
    /// Static core for tracking and transitioning high-level game state. Contains no UnityEngine
    /// references of its own (CustomLogger is the only Unity-touching dependency); the
    /// domain-reload reset lives in <see cref="GameStateUnityBootstrapper"/>.
    /// Pausing is a SIMULATION concern: <see cref="IsSimulationGated"/> tells the action queue to hold
    /// back non-bypass actions. Visual time scaling is intentionally not handled here - views can
    /// react to <see cref="GameStateChangedEvent"/> and scale time themselves.
    /// </summary>
    [AutoStaticsCleanup]
    public static class GameStateHandler {
        #region Public Fields
        public static GameState CurrentState { get; private set; } = GameState.NONE;
        public static GameState PreviousState { get; private set; } = GameState.NONE;

        /// <summary>Number of interrupted states waiting to be restored by <see cref="PopState"/>.</summary>
        public static int StackDepth => stateStack.Count;

        /// <summary>True while the simulation must not advance (Paused / InUI).</summary>
        public static bool IsSimulationGated => CurrentState == GameState.Paused || CurrentState == GameState.InUI;

        public static event Action<GameState, GameState> OnStateChanged;
        #endregion

        #region Private Fields
        private static readonly Dictionary<GameState, HashSet<GameState>> allowedTransitions = new();
        private static readonly Stack<GameState> stateStack = new();

        private static bool useTransitionRules;
        #endregion

        #region Lifecycle
        /// <summary>
        /// Clears all static state. Called by <see cref="GameStateUnityBootstrapper"/> on domain
        /// reload / before scene load, and directly by tests.
        /// </summary>
        public static void Reset() {
            CurrentState = GameState.NONE;
            PreviousState = GameState.NONE;
            allowedTransitions.Clear();
            stateStack.Clear();
            useTransitionRules = false;
            OnStateChanged = null;
        }
        #endregion

        #region Public API
        public static bool ChangeState(GameState newState, bool byForce = false) {
            if (newState == CurrentState && !byForce) {
                return false;
            }

            if (useTransitionRules && !byForce && !IsTransitionAllowed(CurrentState, newState)) {
                CustomLogger.LogWarning(true, $"[GameStateHandler] Blocked transition {CurrentState} to {newState}");
                return false;
            }

            PreviousState = CurrentState;
            CurrentState = newState;

            CustomLogger.Log(true, $"[GameStateHandler] Changed state from {PreviousState} to {CurrentState}");
            OnStateChanged?.Invoke(PreviousState, CurrentState);
            EventBus<GameStateChangedEvent>.Raise(new GameStateChangedEvent(PreviousState, CurrentState));
            return true;
        }

        /// <summary>
        /// Saves the CURRENT state on the stack, then forces a move to <paramref name="newState"/>.
        /// Use for resumable interruptions (entering Paused or InUI from Playing/Combat).
        /// </summary>
        public static void PushState(GameState newState) {
            stateStack.Push(CurrentState);
            ChangeState(newState, byForce: true);
        }

        /// <summary>
        /// Pops the last saved state and forces a return to it. No-ops with a warning if the stack is empty.
        /// </summary>
        public static void PopState() {
            if (stateStack.Count == 0) {
                CustomLogger.LogWarning(true, "[GameStateHandler] No state to restore. Empty stack");
                return;
            }

            ChangeState(stateStack.Pop(), byForce: true);
        }

        /// <summary>
        /// Whitelists a single from-to transition. Once any transition is registered, ChangeState enforces
        /// the whitelist for every non-forced call - states with no registered entry allow all transitions out.
        /// </summary>
        public static void AllowTransition(GameState fromState, GameState toState) {
            if (!allowedTransitions.TryGetValue(fromState, out HashSet<GameState> set)) {
                set = new HashSet<GameState>();
                allowedTransitions[fromState] = set;
            }

            set.Add(toState);
            useTransitionRules = true;
        }

        public static bool IsState(GameState state) => CurrentState == state;
        public static bool WasState(GameState state) => PreviousState == state;
        #endregion

        #region Private API
        private static bool IsTransitionAllowed(GameState from, GameState to) {
            // States with no registered entries are unrestricted - lets you opt in to rules gradually per-state.
            return !allowedTransitions.TryGetValue(from, out HashSet<GameState> set) || set.Contains(to);
        }
        #endregion
    }
}