using System.Collections.Generic;
using Blackbox.Core.Logger;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Blackbox.Runtime.Services.EventBus {
    [AutoStaticsCleanup]
    public static class EventBus<T> where T : IEvent {
        #region Event Bindings Data
        //HashSet of all available Events
        [AutoStaticsCleanup]
        private static readonly HashSet<IEventBinding<T>> bindings = new();

        // Reused scratch list for Raise() so no allocation happens per-call.
        [AutoStaticsCleanup]
        private static readonly List<IEventBinding<T>> snapshot = new();
        #endregion
        
        #region Static Constructor
        
        static EventBus() => EventBusUtil.RegisterClear(Clear);
        
        #endregion
        
        #region Event Binding API
        /// <summary>
        /// Allows Scripts to add binding events to the EventBus System
        /// </summary>
        /// <param name="binding">IEventBinding Type</param>
        public static void AddBinding(IEventBinding<T> binding) => bindings.Add(binding);
        
        /// <summary>
        /// Allows Scripts to add binding events to the EventBus System
        /// </summary>
        /// <param name="binding">IEventBinding Type</param>
        public static void RemoveBinding(IEventBinding<T> binding) => bindings.Remove(binding);
        #endregion
        
        #region Event API
        /// <summary>
        /// Raise the event by searching the Hashset of Event and Invoking respective event type
        /// </summary>
        /// <param name="event"></param>
        public static void Raise(T @event) {
            snapshot.Clear();
            snapshot.AddRange(bindings);

            for (int i = 0; i < snapshot.Count; i++) {
                var binding = snapshot[i];
                if (bindings.Contains(binding)) {
                    binding.OnEvent(@event);
                    binding.OnEventNoArgs.Invoke();
                }
            }
        }
        
        /// <summary>
        /// Clears all bindings from HashSet
        /// </summary>
        static void Clear() {
            CustomLogger.Log(true,$"Clearing {typeof(T).Name} EventBus");
            bindings.Clear();
        }
        
        /// <summary>
        /// Pauses execution until this bus's event type is next raised.
        /// </summary>
        public static Awaitable<T> NextEventAsync() {
            var acs = new AwaitableCompletionSource<T>();
            EventBinding<T> binding = null;

            binding = new EventBinding<T>((T eventData) => {
                RemoveBinding(binding); // Clean up immediately
                acs.TrySetResult(eventData);
            });

            AddBinding(binding);
            return acs.Awaitable;
        }
        #endregion
    }
}