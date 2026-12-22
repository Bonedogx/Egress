using System;
using System.Collections.Generic;
using Blackbox.Core.Logger;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Blackbox.Runtime.Services.EventBus {
    /// <summary>
    /// Contains the methods and properties related to event buses and types in the Unity application.
    /// </summary>
    public static class EventBusUtil {
        #region Event List

        private static readonly List<Action> ClearDelegates = new();

        #endregion
        
        #region Internal API
        
        internal static void RegisterClear(Action clear) => ClearDelegates.Add(clear);
        
        #endregion
        

        public static void ClearAllBuses() {
            CustomLogger.Log(true, "Clearing all event buses........");
            for (int i = 0; i < ClearDelegates.Count; i++) {
                ClearDelegates[i]();
            }
        }
        
#if UNITY_EDITOR
        
        public static PlayModeStateChange PlayModeStateChange { get; set; }
        
        /// <summary>
        /// Subscribes to play mode changes so buses are cleared when entering play mode
        /// statics survive between sessions. 
        /// </summary>
        [InitializeOnLoadMethod]
        public static void InitializeEditor() {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }
        

        


        private static void OnPlayModeStateChanged(PlayModeStateChange state) {
            PlayModeStateChange = state;
            if (state == PlayModeStateChange.ExitingPlayMode) {
                ClearAllBuses();
            }
        }

#endif

    }
}