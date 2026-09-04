using System;
using System.Net;
using UnityEngine;

namespace UnityUtils {
    /// <summary>
    /// Abstract base class providing core state management and event hooks for a timer
    /// </summary>
    public abstract class Timer : IDisposable{
        public float CurrentTime { get; protected set; }
        public bool isRunning { get; protected set; }

        protected float initialTime;
        
        public float Progress => Mathf.Clamp(CurrentTime/ initialTime, 0, 1);
        
        public Action OnTimerStart = delegate { };
        public Action OnTimerStop = delegate { };

        protected Timer(float value) {
            initialTime = value;
        }

        public void Start() {
            CurrentTime = initialTime;
            if (!isRunning) {
                isRunning = true;
                TimerManager.RegisterTimer(this);
                OnTimerStart?.Invoke();
            }
        }

        public void Stop() {
            if (isRunning) {
                isRunning = false;
                TimerManager.DeregisterTimer(this);
                OnTimerStop?.Invoke();
            }
        }

        public abstract void Tick();
        public abstract bool isFinished { get; }
        
        public void Rusume() => isRunning = true;
        public void Pause() => isRunning = false;
        
        public virtual void Reset() => CurrentTime = initialTime;

        public virtual void Reset(float newTime) {
            initialTime = newTime;
            Reset();
        }

        private bool disposed;

        ~Timer() {
            Dispose(false);
        }

        public void Dispose() {
            Dispose(true);
        }

        protected virtual void Dispose(bool disposing) {
            if (disposed) return;

            if (disposing) {
                TimerManager.DeregisterTimer(this);
            }
            
            disposed = true;
        }
    }
}