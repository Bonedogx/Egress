using System;
using System.Net.Http.Headers;
using UnityEngine;

namespace Blackbox.Utils {
    [Serializable]
    public class TimedInputBuffer : TimedInputBuffer<bool> {
        public void Set() => Set(true);
        public bool TryConsume() => TryConsume(out _);
    }
    
    [Serializable]
    public class TimedIntInputBuffer : TimedInputBuffer<int> { }
    
    [Serializable]
    public class TimedFloatInputBuffer : TimedInputBuffer<float> { }
    
    [Serializable]
    public class TimedVector2InputBuffer : TimedInputBuffer<Vector2> { }
    
    [Serializable]
    public class TimedInputBuffer<T> {
        #region Inspector
        [SerializeField, Min(0f)] private float holdTime = 0.12f;
        [SerializeField] private T bufferedValue;
        #endregion
        
        #region Private Fields
        private float expiryTime = float.NegativeInfinity;
        private bool hasBufferedInput;
        #endregion
        
        #region Public Fields
        public bool HasBuffer => hasBufferedInput && Time.time <= expiryTime;
        public float HoldTime => holdTime;
        public T Value => bufferedValue;
        #endregion
        
        #region Public API
        public void Set(T value) {
            bufferedValue = value;
            hasBufferedInput = true;
            expiryTime = Time.time + holdTime;
        }

        public void Consume() {
            hasBufferedInput = false;
            expiryTime = float.NegativeInfinity;
            bufferedValue = default;
        }

        public bool TryConsume(out T value) {
            if (!HasBuffer) {
                value = default;
                return false;
            }
            
            value = bufferedValue;
            Consume();
            return true;
        }
        
        public void SetHoldTIme(float seconds) => holdTime = Mathf.Max(0f,  seconds);
        
        #endregion
        
    }
}