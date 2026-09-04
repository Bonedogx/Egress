using System;
using System.Collections.Generic;
using Blackbox.Logger;
using Blackbox.EventBus;
using UnityEngine;

namespace Blackbox.Game {
    /// <summary>
    /// Static engine-agnostic core for tracking and transitioning high-level game state.
    /// Intended to be driven by a than MonoBehaviour (e.g. GameManager.cs etc....)
    /// rather than owning any Unity Lifecycle function itself - it keeps the stat logic testable and decoupled from a MonoBehaviour
    /// </summary>
    public static class GameStateHandler {
        #region Public Fields
        public static GameState CurrentState { get; private set; } = GameState.NONE;
        public static GameState PreviousState { get; private set; } = GameState.NONE;

        public static event Action<GameState, GameState> OnStateChanged;
        #endregion
        
        #region Private Fields
        private static readonly Dictionary<GameState, float> timeScaleOverrides = new();
        private static readonly Dictionary<GameState, HashSet<GameState>> allowedTransitions = new();
        private static readonly Stack<GameState> stateStack = new();

        private static bool useTransitionRules;
        #endregion
        
        #region Lifecycle | LoadType Subsystem Registration
        /// <summary>
        /// Clears all static state on domain reload/ before scene load.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() {
            CurrentState = GameState.NONE;
            PreviousState = GameState.NONE;
            timeScaleOverrides.Clear();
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
            
            CustomLogger.Log(true, $"[GameStateHandler] Changed state from {PreviousState} to {CurrentState}]");
            OnStateChanged?.Invoke(PreviousState, CurrentState);
            EventBus<GameStateChangedEvent>.Raise(new GameStateChangedEvent(PreviousState, CurrentState));
            return true;
        }

        /// <summary>
        /// Pushed the current state onto a stack and forces a move to newState.
        /// Use for interruptions that should be resumable (e.g. entering Paused or In UI from Playing).
        /// </summary>
        /// <param name="newState"></param>
        public static void PushState(GameState newState) {
            stateStack.Push(newState);
            ChangeState(newState, byForce: true);
        }
        
        /// <summary>
        /// Pops the last pushed stat and forces a return to it. No-ops with a warning if stack is empty. 
        /// </summary>
        public static void PopState() {
            if (stateStack.Count == 0) {
                CustomLogger.LogWarning(true, $"[GameStateHandler] No state to remove. Empty stack");
                return;
            }

            ChangeState(stateStack.Pop(), byForce: true);
        }
        
        /// <summary>
        /// Whitelists a single from-to transition. Once any transition is registered. ChangedState enforces
        /// the whitelist for every non-forced call - states with no registered entry allow all transitions out. 
        /// </summary>
        /// <param name="fromState"></param>
        /// <param name="toState"></param>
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
        static bool IsTransitionAllowed(GameState from, GameState to) {
            // States with no registered entries are unrestricted - lets you opt in to rules gradually per-state.
            return !allowedTransitions.TryGetValue(from, out HashSet<GameState> set) || set.Contains(to);
        }
        #endregion
    }
}