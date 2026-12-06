using Blackbox.Core.Attributes;
using UnityEngine;
using UnityEngine.Events;

namespace Blackbox.Runtime.Services.EventChannel {
    /// <summary>
    /// Base abstract Event Listener that will act as a Listener on an object.
    /// Will take in Event Channel Scriptable Object through the Unity Action interface ui
    /// Each Type of Event Channel will inherite from this base abstract class
    /// </summary>
    /// <typeparam name="T"></typeparam>
    [AddComponentMenu("Blackbox/Services/Generic Event Listener")]
    public abstract class EventListener<T> : MonoBehaviour {
        #region Inspector Fields
        [Title("Event Listener")]
        [LabelText("Event Channel SO Reference")]
        [SerializeField] private EventChannel<T> eventChannel;
        [LabelText("Unity Event Channel Reference")]
        [SerializeField] private UnityEvent<T> unityEvent;
        #endregion
        
        #region Unity Lifecycle
        protected void Awake() {
            eventChannel.Register(this);
        }

        protected void OnDestroy() {
            eventChannel.Deregister(this);
        }
        #endregion
        
        #region Event API
        public void Raise(T value) {
            unityEvent?.Invoke(value);
        }
        #endregion
    }
    
    public class EventListener : EventListener<Empty> { }
}