using System;

namespace Blackbox.Runtime.Services.EventBus {
    /// <summary>
    /// Interface that takes in a Type and creates two Actions
    /// OnEvent with object type
    /// OnEventNoArgs with no Object attached
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public interface IEventBinding<T> {
        public Action<T> OnEvent { get; set; }
        public Action OnEventNoArgs { get; set; }
    }
    
    public class EventBinding<T> : IEventBinding<T> where T : IEvent {
        #region Private Fields
        private Action<T> onEvent = _ => { };
        private Action onEventNoArgs = () => { };
        #endregion
        
        #region Event Binding Setters
        /// <summary>
        /// Get OnEventBinding of OnEvent and sets its value
        /// </summary>
        Action<T> IEventBinding<T>.OnEvent {
            get => onEvent;
            set => onEvent = value;
        }
        /// <summary>
        /// Get OnEventBinding of OnEventNoArgs and sets its value
        /// </summary>
        Action IEventBinding<T>.OnEventNoArgs {
            get => onEventNoArgs;
            set => onEventNoArgs = value;
        }
        #endregion
        
        #region Event Bindings API
        // Concretes methods to create or remove both types of events. 
        public EventBinding(Action<T> onEvent) => this.onEvent = onEvent;
        public EventBinding(Action onEventNoArgs) => this.onEventNoArgs = onEventNoArgs;
    
        public void Add(Action onEvent) => onEventNoArgs += onEvent;
        public void Remove(Action onEvent) => onEventNoArgs -= onEvent;
    
        public void Add(Action<T> onEvent) => this.onEvent += onEvent;
        public void Remove(Action<T> onEvent) => this.onEvent -= onEvent;
        #endregion
    }
}
