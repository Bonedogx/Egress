using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.Services.EventChannel {
    /// <summary>
    /// Base Scriptable Object that will hold the event type, making the event globally accessible. 
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public abstract class EventChannel<T> : ScriptableObject {
        #region Private Fields
        private readonly HashSet<EventListener<T>> observers = new();
        #endregion
        
        #region Public API
        public void Invoke(T value) {
            foreach (var observer in observers) {
                observer.Raise(value);
            }
        }
        
        public void Register(EventListener<T> observer) => observers.Add(observer);
        public void Deregister(EventListener<T> observer) => observers.Remove(observer);
        #endregion
    }
    
    public readonly struct Empty { }
        
    [CreateAssetMenu(menuName = "Blackbox/Events/EventChannel")]
    public class EventChannel : EventChannel<Empty> { }
}