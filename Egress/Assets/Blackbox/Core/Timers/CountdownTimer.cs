namespace Blackbox.Core.Timers {
    /// <summary>
    /// A timer that counts backwards from a set duration to zero.
    /// </summary>
    public class CountdownTimer : Timer {
        /// <summary> Creates a new countdown timer with a specific duration. </summary>
        public CountdownTimer(float value) : base(value) { }
        
        /// <summary>
        /// Subtracts time from the countdown. Automatically stops when hitting zero.
        /// </summary>
        public override void Tick() {
            if (isRunning && CurrentTime > 0) {
                CurrentTime -= UnityEngine.Time.deltaTime;
            }
            
            if (isRunning && CurrentTime <= 0) {
                CurrentTime = 0; // Clean up any negative overshoot
                Stop();
            }
        }
        
        /// <summary> True if the timer has reached zero. </summary>
        public override bool isFinished => CurrentTime <= 0;
        
    }
}