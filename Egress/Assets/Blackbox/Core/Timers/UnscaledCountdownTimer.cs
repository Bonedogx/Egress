using UnityEngine;

namespace Blackbox.Core.Timers {
    public class UnscaledCountdownTimer : CountdownTimer {
        public UnscaledCountdownTimer(float duration) : base(duration) {
        }

        public override void Tick() {
            if (!isRunning) return;

            CurrentTime -= Time.unscaledDeltaTime;

            if (CurrentTime <= 0f) {
                CurrentTime = 0f;
                Stop();
            }
        }
    }
}