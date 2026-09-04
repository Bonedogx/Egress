using System;
using System.Collections.Generic;
using System.Reflection;
using Blackbox.Logger;
using Blackbox.Utils;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Blackbox.EventBus {
    /// <summary>
    /// Contains the methods and properties related to event buses and types in the Unity application.
    /// </summary>
    public static class EventBusUtil {
        #region Event Lists
        public static IReadOnlyList<Type> EventTypes { get; set; }
        public static IReadOnlyList<Type> EventBusTypes { get; set; }

        private static readonly List<Action> ClearDelegates = new();
        #endregion
        
        #region Unity Editor Methods
        #if UNITY_EDITOR
        public static PlayModeStateChange PlayModeStateChange { get; set; }
        
        /// <summary>
        /// Initializes the Editor components of the EventBusUtil.
        /// [InitializeOnLoadMethod] causes this method to be called when a script is loaded or when entering Play Mode in Editor.
        /// The methods sets up a subscriber to the playModeStateChanged event to allow actions to be performed when the Editor's play mode changes. 
        /// </summary>
        [InitializeOnLoadMethod]
        public static void InitializeEditor() {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }
        
        /// <summary>
        /// Clears all Busses when the Editor changes its play mode states
        /// </summary>
        /// <param name="state">The Player Mode State Change [Only for Editor Purposes]</param>
        static void OnPlayModeStateChanged(PlayModeStateChange state) {
            PlayModeStateChange = state;
            if (state == PlayModeStateChange.ExitingEditMode) {
                ClearAllBuses();
            }
        }
        #endif

        /// <summary>
        /// Initializes all buses before scene loaded
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Initialized() {
            EventTypes = PredefinedAssemblyUtil.GetTypes(typeof(IEvent));
            EventBusTypes = InitializeAllBuses();
            CacheClearDelegates();
        }
        #endregion
        
        #region Private API
        private static List<Type> InitializeAllBuses() {
            var eventBusTypes = new List<Type>();

            var typedef = typeof(EventBus<>);
            foreach (var eventType in EventTypes) {
                var busType = typedef.MakeGenericType(eventType);
                eventBusTypes.Add(busType);
            }
            
            return eventBusTypes;
        }

        /// <summary>
        /// Resolves each bus type's static Clear() method once and caches it as a delegate,
        /// so ClearAllBuses() avoids repeated reflection lookups on every play mode change.
        /// </summary>
        private static void CacheClearDelegates() {
            ClearDelegates.Clear();
            for (int i = 0; i < EventBusTypes.Count; i++) {
                MethodInfo clearMethod = EventBusTypes[i].GetMethod("Clear", BindingFlags.Static | BindingFlags.NonPublic);
                if (clearMethod == null) {
                    CustomLogger.LogWarning(true, $"EventBusUtil: Could not find Clear() on {EventBusTypes[i].Name}");
                    continue;
                }
                ClearDelegates.Add((Action)Delegate.CreateDelegate(typeof(Action), clearMethod));
            }
        }
        #endregion
        
        #region Public API
        /// <summary>
        /// Clears All Buses when editor or application has stopped
        /// </summary>
        public static void ClearAllBuses() {
            CustomLogger.Log(true,"Clearing all buses.....");
            for (int i = 0; i < ClearDelegates.Count; i++) {
                ClearDelegates[i]();
            }
        }
        #endregion
    }
}