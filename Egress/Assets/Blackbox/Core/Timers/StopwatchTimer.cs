namespace Blackbox.Core.Timers {
    /// <summary>
    /// A timer that starts at zero and counts upwards indefinitely.
    /// </summary>
    public class StopwatchTimer : Timer {
        /// <summary> Creates a stopwatch starting at 0. </summary>
        public StopwatchTimer() : base(0) { }
        
        /// <summary>
        /// Adds time to the stopwatch if it is currently running.
        /// </summary>
        public override void Tick() {
            if (isRunning) {
                CurrentTime += UnityEngine.Time.deltaTime;
            }
        }

        public override bool isFinished => false;

        /// <summary> Resets the stopwatch back to zero. </summary>
        public override void Reset() => CurrentTime = 0;
        
        /// <summary> Returns the current elapsed time. </summary>
        public float GetTime() => CurrentTime;
    }
}